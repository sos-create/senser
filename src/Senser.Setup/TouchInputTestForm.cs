using System.Drawing;
using System.Runtime.InteropServices;

namespace Senser.Setup;

internal sealed class TouchInputTestForm : Form
{
    private const int WmTouch = 0x0240;
    private const uint TouchDown = 0x0002;
    private const uint TouchMove = 0x0001;
    private const uint TouchUp = 0x0004;

    private readonly Label _headline = new();
    private readonly Label _details = new();
    private readonly Panel _surface = new();
    private int _touchEvents;
    private int _touchPoints;
    private bool _registered;

    public TouchInputTestForm()
    {
        Text = "Senser — проверка реального касания";
        Width = 720;
        Height = 540;
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;

        _headline.Dock = DockStyle.Top;
        _headline.Height = 64;
        _headline.TextAlign = ContentAlignment.MiddleCenter;
        _headline.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        _headline.Text = "Коснись экрана пальцем";
        
        _details.Dock = DockStyle.Bottom;
        _details.Height = 70;
        _details.Padding = new Padding(12);
        _details.TextAlign = ContentAlignment.MiddleCenter;
        _details.Font = new Font("Segoe UI", 10F);
        _details.Text = "Пока нет полученных WM_TOUCH-событий.";

        _surface.Dock = DockStyle.Fill;
        _surface.BorderStyle = BorderStyle.FixedSingle;
        _surface.BackColor = Color.White;
        _surface.Paint += (_, e) =>
        {
            using var brush = new SolidBrush(Color.FromArgb(230, 235, 242));
            using var font = new Font("Segoe UI", 20F, FontStyle.Bold);
            var text = _touchPoints == 0 ? "ОБЛАСТЬ ПРОВЕРКИ" : "КАСАНИЕ ПОЛУЧЕНО";
            var size = e.Graphics.MeasureString(text, font);
            e.Graphics.DrawString(text, font, brush,
                Math.Max(0, (_surface.Width - size.Width) / 2),
                Math.Max(0, (_surface.Height - size.Height) / 2));
        };

        Controls.Add(_surface);
        Controls.Add(_details);
        Controls.Add(_headline);
        Shown += (_, _) =>
        {
            _registered = RegisterTouchWindow(Handle, 0);
            _headline.Text = _registered
                ? "Коснись экрана пальцем в любой точке"
                : "Windows не смогла включить приём WM_TOUCH для этого окна";
            if (!_registered)
                _details.Text = "Ошибка RegisterTouchWindow: " + Marshal.GetLastWin32Error();
        };
        FormClosed += (_, _) =>
        {
            if (_registered)
                UnregisterTouchWindow(Handle);
        };
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmTouch)
        {
            var count = (uint)(message.WParam.ToInt64() & 0xFFFF);
            var inputs = new TouchInput[count];

            try
            {
                if (count > 0 &&
                    GetTouchInputInfo(message.LParam, count, inputs, Marshal.SizeOf<TouchInput>()))
                {
                    _touchEvents += inputs.Length;
                    _touchPoints = inputs.Length;
                    var first = inputs[0];
                    var point = PointToClient(new Point(first.X / 100, first.Y / 100));
                    var phase = (first.Flags & TouchDown) != 0 ? "касание" :
                                (first.Flags & TouchUp) != 0 ? "отпускание" :
                                (first.Flags & TouchMove) != 0 ? "движение" : "событие";

                    _headline.Text = "СЕНСОР ПЕРЕДАЁТ КАСАНИЯ";
                    _details.Text =
                        "Событий: " + _touchEvents +
                        " | Точек в пакете: " + _touchPoints +
                        Environment.NewLine +
                        "Последняя точка: X=" + point.X + ", Y=" + point.Y +
                        " | " + phase;

                    _surface.Invalidate();
                }
            }
            finally
            {
                CloseTouchInputHandle(message.LParam);
            }

            message.Result = IntPtr.Zero;
            return;
        }

        base.WndProc(ref message);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TouchInput
    {
        public int X;
        public int Y;
        public IntPtr Source;
        public int Id;
        public uint Flags;
        public uint Mask;
        public uint Time;
        public IntPtr ExtraInfo;
        public int ContactX;
        public int ContactY;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterTouchWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterTouchWindow(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetTouchInputInfo(
        IntPtr touchInputHandle,
        uint inputCount,
        [Out] TouchInput[] inputs,
        int size);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseTouchInputHandle(IntPtr touchInputHandle);
}
