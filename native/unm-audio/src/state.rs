// state.rs
use std::collections::HashMap;
use parking_lot::Mutex;
use std::sync::{Arc, LazyLock};
use crate::decode::DecodedSound;
use std::thread;
use cpal::traits::{DeviceTrait, StreamTrait};


static INITED: Mutex<bool> = Mutex::new(false);
static DEVICES: Mutex<Vec<cpal::Device>> = Mutex::new(Vec::new());
static SOUNDS: LazyLock<Mutex<HashMap<String, Arc<DecodedSound>>>> = LazyLock::new(|| Mutex::new(HashMap::new()));
static STREAM_CONFIG: Mutex<Option<(u32, u16)>> = Mutex::new(None);

pub fn is_inited() -> bool {
    *INITED.lock()
}

pub fn get_target_channels() -> u16 {
    STREAM_CONFIG.lock().map(|(_, ch)| ch).unwrap_or(2)
}

pub fn get_target_sample_rate() -> u32 {
    STREAM_CONFIG.lock().map(|(sr, _)| sr).unwrap_or(48000)
}

pub fn set_devices(devices: Vec<cpal::Device>) {
    *DEVICES.lock() = devices;
}

pub fn get_devices() -> Vec<cpal::Device> {
    DEVICES.lock().clone()
}

pub fn add_sound(name: String, sound: DecodedSound) {
    SOUNDS.lock().insert(name, Arc::new(sound));
}

#[allow(dead_code)]
pub fn get_sound(name: &str) -> Option<Arc<DecodedSound>> {
    SOUNDS.lock().get(name).cloned()
}


pub fn init_stream(device: cpal::Device) -> bool {
    let Ok(cfg) = device.default_output_config() else { return false };
    let stream_cfg = cfg.into();

    thread::spawn(move || {
        let Ok(stream) = device.build_output_stream(
            &stream_cfg,

            |data: &mut [f32], _| data.fill(0.0),
            |err| eprintln!("Stream error: {err}"),
            None,
        ) else { return };

        if stream.play().is_ok() {
            loop { thread::park(); }
        }
    });

    *INITED.lock() = true;
    true
}