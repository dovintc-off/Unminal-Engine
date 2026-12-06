using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Unminal.Core.Input;

public static class Input {
    private static MouseState? mouse;
    private static KeyboardState? keyboard;    

    private static MouseState? prevMouse;
    private static KeyboardState? prevKeyboard;

    public static void Update(KeyboardState k, MouseState m) {
        prevKeyboard = keyboard;
        keyboard = k;

        prevMouse = mouse;
        mouse = m;
    }

    public static bool GetKey(Keys key) => keyboard!.IsKeyDown(key);
    public static bool GetKeyDown(Keys key) => keyboard!.IsKeyDown(key) && !prevKeyboard!.IsKeyDown(key);
    public static bool GetKeyUp(Keys key) => !keyboard!.IsKeyDown(key) && prevKeyboard!.IsKeyDown(key);
    public static bool GetMouseButton(MouseButton button) => mouse!.IsButtonDown(button);
    public static bool GetMouseButtonDown(MouseButton button) => mouse!.IsButtonDown(button) && !prevMouse!.IsButtonDown(button);
    public static bool GetMouseButtonUp(MouseButton button) => !mouse!.IsButtonDown(button) && prevMouse!.IsButtonDown(button);
    public static Vector2 GetMousePosition() => mouse!.Position;
    public static float GetMouseScrollDelta() => mouse?.ScrollDelta.Y ?? 0f;

    [Obsolete("Don't use it. This may break the Input API abstraction. (only in extreme cases)", false)]
    public static MouseState GetRawMouseState() => mouse!;
    [Obsolete("Don't use it. This may break the Input API abstraction. (only in extreme cases)", false)]
    public static KeyboardState GetRawKeyboardState() => keyboard!;
}   