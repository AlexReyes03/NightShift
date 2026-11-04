using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Solo para probar en Mac: macOS no reconoce los controles en modo Xbox (XInput), como el Acer NGR200.
// tools/control_mac/puente_control.py lee el control por USB y manda su estado aquí; este script lo
// presenta al juego como un control normal. En Windows no hace falta: Unity lo detecta directamente.
// Se activa en el Editor, o en un build con:  -padBridge
public class NightShift_PadBridge : MonoBehaviour
{
    const int Port = 47777;
    const int PacketSize = 12;   // botones (2) + gatillos (2) + palancas (8), como en XInput

    UdpClient socket;
    Gamepad pad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
#if !UNITY_EDITOR
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-padBridge") < 0) return;
#endif
        var go = new GameObject("NightShift_PadBridge");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_PadBridge>();
    }

    void Start()
    {
        try { socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, Port)); }
        catch (SocketException e) { Debug.LogWarning("[PadBridge] No se pudo abrir el puerto: " + e.Message); }
    }

    void Update()
    {
        if (socket == null) return;
        byte[] latest = null;
        var from = new IPEndPoint(IPAddress.Any, 0);
        while (socket.Available > 0) latest = socket.Receive(ref from);
        if (latest == null || latest.Length != PacketSize) return;

        if (pad == null)
        {
            pad = InputSystem.AddDevice<Gamepad>("Control por puente");
            pad.MakeCurrent();
            Debug.Log("[PadBridge] Control conectado");
        }
        InputSystem.QueueStateEvent(pad, ToState(latest));
    }

    static GamepadState ToState(byte[] p)
    {
        ushort b = System.BitConverter.ToUInt16(p, 0);
        var state = new GamepadState
        {
            leftTrigger = p[2] / 255f,
            rightTrigger = p[3] / 255f,
            leftStick = Stick(p, 4),
            rightStick = Stick(p, 8),
        };
        void Map(int bit, GamepadButton button) { if ((b >> bit & 1) != 0) state = state.WithButton(button); }
        Map(0, GamepadButton.DpadUp); Map(1, GamepadButton.DpadDown); Map(2, GamepadButton.DpadLeft); Map(3, GamepadButton.DpadRight);
        Map(4, GamepadButton.Start); Map(5, GamepadButton.Select); Map(6, GamepadButton.LeftStick); Map(7, GamepadButton.RightStick);
        Map(8, GamepadButton.LeftShoulder); Map(9, GamepadButton.RightShoulder);
        Map(12, GamepadButton.South); Map(13, GamepadButton.East); Map(14, GamepadButton.West); Map(15, GamepadButton.North);
        return state;
    }

    static Vector2 Stick(byte[] p, int offset) => new Vector2(
        Mathf.Clamp(System.BitConverter.ToInt16(p, offset) / 32767f, -1f, 1f),
        Mathf.Clamp(System.BitConverter.ToInt16(p, offset + 2) / 32767f, -1f, 1f));

    void OnDestroy()
    {
        socket?.Close();
        if (pad != null) InputSystem.RemoveDevice(pad);
    }
}
