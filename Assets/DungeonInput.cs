using UnityEngine;
using UnityEngine.InputSystem;

// Keep prompts and aiming on the last active device. A resting stick cannot steal mouse aim.
public static class DungeonInput
{
    static int frame=-1;
    static bool active;
    public static Vector2 LeftStick(Gamepad pad)
    {
        Vector2 v=pad.leftStick.ReadValue();
        return v.sqrMagnitude>.0144f ? Vector2.ClampMagnitude(v,1) : Vector2.zero;
    }
    public static bool Pad
    {
        get
        {
            var pad=Gamepad.current;
            if(pad==null) return active=false;
            if(frame==Time.frameCount) return active;
            frame=Time.frameCount;
            var mouse=Mouse.current;
            if(Keyboard.current?.anyKey.wasPressedThisFrame==true ||
               (mouse!=null && (mouse.delta.ReadValue().sqrMagnitude>1 ||
               mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)))
                active=false;
            if(LeftStick(pad)!=Vector2.zero ||
               pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame ||
               pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
               pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
               pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
               pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
               pad.dpad.ReadValue().sqrMagnitude>.1f || (mouse==null && Keyboard.current==null))
                active=true;
            return active;
        }
    }
    public static Vector2 Move
    {
        get
        {
            var p=Gamepad.current;
            if(p!=null)
            {
                Vector2 stick=LeftStick(p);
                if(stick!=Vector2.zero)return stick;
            }
            var k=Keyboard.current;
            return k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue()).normalized;
        }
    }
    public static bool Use => Keyboard.current?.eKey.wasPressedThisFrame==true || Gamepad.current?.leftTrigger.wasPressedThisFrame==true;
    public static bool Back => Keyboard.current?.escapeKey.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true;
    public static bool Bag => Keyboard.current?.iKey.wasPressedThisFrame==true || Gamepad.current?.rightTrigger.wasPressedThisFrame==true;
    public static bool Map => Keyboard.current?.mKey.wasPressedThisFrame==true || Gamepad.current?.selectButton.wasPressedThisFrame==true;
    public static bool ConfirmEnd => Keyboard.current?.enterKey.wasPressedThisFrame==true || Gamepad.current?.buttonSouth.wasPressedThisFrame==true;
    public static string Hint(string keyboard,string pad) => Pad?pad:keyboard;
}
