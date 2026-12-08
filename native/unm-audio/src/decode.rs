// decode.rs
use std::io::Cursor;
use symphonia::core::{audio::SampleBuffer, sample};
use symphonia::core::codecs::DecoderOptions;
use symphonia::core::formats::FormatOptions;
use symphonia::core::io::MediaSourceStream;
use symphonia::core::meta::MetadataOptions;
use symphonia::core::probe::Hint;
use rubato::{Resampler, SincFixedIn, SincInterpolationParameters, SincInterpolationType, WindowFunction};

#[allow(dead_code)]
#[derive(Clone)]
pub struct DecodedSound {
    pub samples: Vec<f32>,
    pub sample_rate: u32,
    pub chanels: u16
}

pub fn decode_audio(data: Vec<u8>, target_channels: u16, target_sample_rate: u32) -> Result<DecodedSound, String> {
    let cur = Cursor::new(data);
    let mss = MediaSourceStream::new(Box::new(cur), Default::default());

    let hint = Hint::new();
    let probed = symphonia::default::get_probe()
                            .format(&hint, mss, &FormatOptions::default(), &MetadataOptions::default())
                            .map_err(|e| format!("Unsupported format: {e}"))?;

    let mut format = probed.format;

    let track = format
        .default_track()
        .ok_or_else(|| "No audio tracks found".to_string())?;

    let track_id = track.id;
    let sample_rate = track
        .codec_params
        .sample_rate
        .ok_or_else(|| "Unknown sample rate".to_string())?;

    let channels = track
        .codec_params
        .channels
        .map(|c| c.count() as u16)
        .unwrap_or(2);

    let mut decoder = symphonia::default::get_codecs()
        .make(&track.codec_params, &DecoderOptions::default())
        .map_err(|e| format!("Failed to create decoder: {e}"))?;

    let mut all_samples: Vec<f32> = Vec::new();
    let mut sample_buf: Option<SampleBuffer<f32>> = None;
    
    while let Ok(packet) = format.next_packet() {
        if packet.track_id() != track_id {
            continue;
        }

        let Ok(decoded) = decoder.decode(&packet) else {
            continue;
        };
        
        let buf = sample_buf.get_or_insert_with(|| {
            let spec = *decoded.spec(); 
            let capacity = decoded.capacity() as u64; 
            SampleBuffer::<f32>::new(capacity, spec)
        });

        buf.copy_interleaved_ref(decoded);
        all_samples.extend_from_slice(buf.samples());
    }
    
    let channel_fixed = convert_channels(all_samples, channels, target_channels);
    let final_samples = resample_audio(
        channel_fixed,
        sample_rate,
        target_sample_rate,
        target_channels as usize,
    )?;

    Ok(DecodedSound {
        samples: final_samples,
        sample_rate,
        chanels: target_channels,
    })
}

fn convert_channels(samples: Vec<f32>, from_channels: u16, to_chanels: u16) -> Vec<f32> {
    if from_channels == to_chanels {
       return samples;
    }

    match (from_channels, to_chanels) {
        (1, 2) => {
            let mut stereo = Vec::with_capacity(samples.len() * 2);
            for s in samples {
                stereo.push(s);
                stereo.push(s);
            }
            stereo
        }  
        (2, 1) => { 
            samples
                .chunks_exact(2)
                .map(|pair| pair[0] + pair[1] * 0.5)
                .collect()
        }
        (n, 1) if n > 2 => {
            samples
                .chunks_exact(n as usize)
                .flat_map(|frame| [frame[0], frame[1]])
                .collect()
        }
        (n, target) => {
            samples
                .chunks_exact(n as usize)
                .flat_map(|frame| std::iter::repeat(frame[0])
                .take(target as usize))
                .collect()
        }
    }
}

fn resample_audio(samples: Vec<f32>, from_rate: u32, to_rate: u32, channels: usize) -> Result<Vec<f32>, String> {
    if from_rate == to_rate || samples.is_empty() {
        return Ok(samples);
    }
    let params = SincInterpolationParameters {
        sinc_len: 128, f_cutoff: 0.95, interpolation: SincInterpolationType::Linear, oversampling_factor: 128, window: WindowFunction::Blackman2
    };

    let ratio = to_rate as f64 / from_rate as f64;
    let frames_count = samples.len() / channels;

    let mut planar: Vec<Vec<f32>> = vec![Vec::with_capacity(frames_count); channels];
    for frame in samples.chunks_exact(channels) {
        for (ch, &sample) in frame.iter().enumerate() {
            planar[ch].push(sample);
        }
    }

    let mut resampler = SincFixedIn::<f32>::new(ratio, 1.0, params, frames_count, channels).map_err(|e| format!("Resampler init error: {e}"))?;
    let resampled_planar = resampler
        .process(&planar, None)
        .map_err(|e| format!("Resample process error: {e}"))?;

    let out_frames = resampled_planar[0].len();
    let mut interleaved = Vec::with_capacity(out_frames * channels);
    for i in 0..out_frames {
        for ch in 0..channels {
            interleaved.push(resampled_planar[ch][i]);
        }
    }

    Ok(interleaved)
}