// lib.rs
use cpal::traits::{HostTrait, DeviceTrait};
use std::ffi::{c_char, CStr};
use std::slice;
mod decode;
mod state;

pub fn convert_to_string(name: *const c_char) -> String {
    let c_str = unsafe { CStr::from_ptr(name) };

    let Ok(name) = c_str.to_str() else {
        println!("Invalid UTF-8 in name");
        return String::new();
    };

    name.to_string()
}

#[unsafe(no_mangle)]         
pub extern "C" fn new_sound(name: *const c_char, data: *const u8, len: usize) {
    if name.is_null() {
        println!("Name is null");
        return;
    }

    if data.is_null() || len == 0 {
        println!("Array is null");
        return;
    }

    let name = convert_to_string(name);

    if name.is_empty() {
        return;
    }

    let bytes = unsafe { slice::from_raw_parts(data, len) }.to_vec();

    let target_channels = state::get_target_channels();
    let target_rate = state::get_target_sample_rate();


    match decode::decode_audio(bytes, target_channels, target_rate) {
        Ok(decoded) => state::add_sound(name.to_owned(), decoded),
        Err(err) => println!("Decode error: {err}"),
    }
}

#[unsafe(no_mangle)]
#[allow(dead_code)]
pub extern "C" fn play(name: *const c_char, time_start: u16) {
    println!("{}", convert_to_string(name));
    println!("{}", time_start);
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
        if let Ok(device_name) = device.name() && device_name == name {
            return state::init_stream(device);
        }
    }

    false
}

#[unsafe(no_mangle)]
pub extern "C" fn get_devices() {
    let host = cpal::default_host();
    
    let Ok(devices) = host.output_devices() else {
        println!("Failed to get devices");
        return;
    };

    state::set_devices(devices.collect());
}