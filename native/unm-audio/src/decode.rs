use std::io::Cursor;
use symphonia::core::audio::SampleBuffer;
use symphonia::core::codecs::DecoderOptions;
use symphonia::core::formats::FormatOptions;
use symphonia::core::io::MediaSourceStream;
use symphonia::core::meta::MetadataOptions;
use symphonia::core::probe::Hint;

#[allow(dead_code)]
#[derive(Clone)]
pub struct DecodedSound {
    pub samples: Vec<f32>,
    pub sample_rate: u32,
    pub chanels: u16
}

pub fn decode_audio(data: Vec<u8>) -> Result<DecodedSound, String>{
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

    while let Ok(packet) = format.next_packet() {
        if packet.track_id() != track_id {
            continue;
        }

        let Ok(decoded) = decoder.decode(&packet) else {
            continue;
        };

        let spec = *decoded.spec();
        let duration = decoded.frames() as u64;

        let mut sample_buf = SampleBuffer::<f32>::new(duration, spec);
        sample_buf.copy_interleaved_ref(decoded);

        all_samples.extend_from_slice(sample_buf.samples());
    }

    Ok(DecodedSound {
        samples: all_samples,
        sample_rate,
        chanels: channels,
    })
}