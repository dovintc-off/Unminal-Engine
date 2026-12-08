// state.rs
use std::collections::HashMap;
use parking_lot::Mutex;
use std::sync::{Arc, LazyLock};
use crate::decode::DecodedSound;
use cpal::traits::DeviceTrait;

static ACTUAL_DEVICE: Mutex<Option<cpal::Device>> = Mutex::new(None);
static DEVICES: Mutex<Vec<cpal::Device>> = Mutex::new(Vec::new());
static SOUNDS: LazyLock<Mutex<HashMap<String, Arc<DecodedSound>>>> = LazyLock::new(|| Mutex::new(HashMap::new()));

pub fn set_actual_device(device: cpal::Device) {
    *ACTUAL_DEVICE.lock() = Some(device)
}

pub fn set_devices(devices: Vec<cpal::Device>) {
    *DEVICES.lock() = devices;
}

#[allow(dead_code)]
pub fn get_device() -> Option<cpal::Device> {
    ACTUAL_DEVICE.lock().clone()
}

pub fn get_devices() -> Vec<cpal::Device> {
    DEVICES.lock().clone()
}

pub fn is_inited() -> bool {
    ACTUAL_DEVICE.lock().is_some()
}

pub fn add_sound(name: String, sound: DecodedSound) {
    SOUNDS.lock().insert(name, Arc::new(sound));
}

#[allow(dead_code)]
pub fn get_sound(name: &str) -> Option<Arc<DecodedSound>> {
    SOUNDS.lock().get(name).cloned()
}

pub fn get_target_channels() -> u16 {
    ACTUAL_DEVICE
        .lock()
        .as_ref()
        .and_then(|dev| dev.default_output_config().ok())
        .map(|cfg| cfg.channels())
        .unwrap_or(2)
}

pub fn get_target_sample_rate() -> u32 {
    ACTUAL_DEVICE
        .lock()
        .as_ref()
        .and_then(|dev| dev.default_output_config().ok())
        .map(|cfg| cfg.sample_rate().0)
        .unwrap_or(48000)
}
