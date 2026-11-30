use std::os::raw::c_char;

#[unsafe(no_mangle)]         
pub extern "C" fn new_sound(
        // СЫРОЙ указатель на начало C строки
        name: *const c_char, 
        // целый байт
        format: u8 ) {

    // Проверка на пустоту!
    if name.is_null() {
        println!("Name is null");
        return;
    }

    // Создаем список с числами от 0 до 255 (для UTF-8)
    let mut bytes: Vec<u8> = Vec::new(); 
    let mut counter = 0;
    loop {
        let _char = unsafe {
            // получаем число по указателю
            *name.add(counter)
        };

        // если стоит 0 (\0) то это конец строки
        if _char == 0 {
            break;
        } else {
            // Добавляем байт в список в формате от 0 до 255 для UTF-8
            bytes.push(_char as u8);
            counter = counter + 1;
        }
    }

    // Конвертируем в нормальную строку
    let name = match String::from_utf8(bytes) {
        // Если получилось просто присваиваем значение
        Ok(value) => value,
        // Не получилось, выводим предупреждение и возвращем ничего
        Err(error) => {
            println!("Some error {}", error);
            return;
        }
    };

    println!("Sound Created!");
    println!("Name: {}", name);
    println!("Format: {}", format);
}