use cpal::traits::{HostTrait, DeviceTrait};
use std::ffi::{c_char, CStr};
use std::slice;

mod state {
    use std::{collections::HashMap, sync::{Mutex, OnceLock}};

    static ACTUAL_DEVICE: Mutex<Option<cpal::Device>> = Mutex::new(None);
    static DEVICES: Mutex<Vec<cpal::Device>> = Mutex::new(Vec::new());
    static SOUNDS: OnceLock<Mutex<HashMap<String, (Vec<u8>, u8)>>> = OnceLock::new();

    pub fn set_device(device: cpal::Device) {
        *ACTUAL_DEVICE.lock().unwrap() = Some(device)
    }

    pub fn get_device() -> Option<cpal::Device> {
        ACTUAL_DEVICE.lock().unwrap().clone()
    }

    pub fn get_devices() -> Vec<cpal::Device> {
        DEVICES.lock().unwrap().clone()
    }

    pub fn is_inited() -> bool {
        ACTUAL_DEVICE.lock().unwrap().is_some()
    }

    pub fn add_device(device: cpal::Device) {
        if let  Ok(mut devices) = DEVICES.lock() {
            devices.push(device);
        }
    }

    pub fn add_sound(name: String, data: Vec<u8>, format: u8) {
        let mutex = SOUNDS.get_or_init(|| Mutex::new(HashMap::new()));

        if let Ok(mut map) = mutex.lock() {
            map.insert(name, (data, format));
        }
    }

    pub fn get_sound(name: &str) -> Option<(Vec<u8>, u8)> {
        let mutex = SOUNDS.get()?;
        let map = mutex.lock().ok()?;

        map.get(name).cloned()
    }
}

#[unsafe(no_mangle)]         
pub extern "C" fn new_sound(name: *const c_char, format: u8, data: *const u8, len: usize) {
    if name.is_null() {
        println!("Name is null");
        return;
    }

    if data.is_null() || len == 0 {
        println!("Array is null");
        return;
    }

    let c_str = unsafe { CStr::from_ptr(name) };

    let Ok(name) = c_str.to_str() else {
        println!("Invalid UTF-8 in name");
        return;
    };

    let bytes: &[u8] = unsafe {slice::from_raw_parts(data, len)};
    let bytes = bytes.to_vec();

    state::add_sound(name.to_owned(), bytes, format);
}

#[unsafe(no_mangle)]
pub extern "C" fn play(name: *const c_char, time_start: u16) {

}

#[unsafe(no_mangle)]
pub extern "C" fn init(name: *const c_char) -> bool {
    if name.is_null() {
        println!("Name is null");
        return false;
    }

    let c_str = unsafe { CStr::from_ptr(name) };

    let Ok(name) = c_str.to_str() else {
        println!("Invalid UTF-8 in name");
        return false;
    };

    for device in state::get_devices() {
        if device.name().unwrap() == name {
            state::set_device(device);
            break;
        }
    }

    if state::is_inited() {
        return true
    } else {
        return false
    }
}

#[unsafe(no_mangle)]
pub extern "C" fn get_devices() {
    let host = cpal::default_host();
    let devices = host.output_devices().unwrap();

    for device in devices {
        state::add_device(device);
    }
}