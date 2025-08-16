using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WPFEmbedFlutter
{
    public class ExeEmbedHost(string exePath) : HwndHost
    {
        private readonly string _exePath = exePath;
        private Process? _process;
        private IntPtr _targetHwnd;
        private bool _isDisposed;

        protected override HandleRef BuildWindowCore(HandleRef hwndParent)
        {
            // 启动目标进程
            _process = StartProcess(_exePath);
            // 等待目标窗口创建
            _targetHwnd = WaitForTargetWindow(_process);
            // 关键步骤：修改窗口样式为子窗口
            MakeWindowChild(_targetHwnd);
            // 设置父子关系
            Win32.SetParent(_targetHwnd, hwndParent.Handle);
            // 返回窗口句柄引用
            return new HandleRef(this, _targetHwnd);
        }

        protected override void DestroyWindowCore(HandleRef hwnd)
        {
            if (_isDisposed) return;
            _isDisposed = true;

            if (_targetHwnd != IntPtr.Zero)
            {
                // 恢复窗口样式
                RestoreWindowStyle(_targetHwnd);

                // 断开父子关系
                Win32.SetParent(_targetHwnd, IntPtr.Zero);
            }

            // 优雅关闭目标进程
            if (_process != null && !_process.HasExited)
            {
                try
                {
                    // 尝试正常关闭
                    if (!_process.CloseMainWindow())
                    {
                        _process.Kill();
                    }
                    _process.WaitForExit(1000);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"进程关闭错误: {ex.Message}");
                }
                finally
                {
                    _process.Dispose();
                    _process = null;
                }
            }
        }

        // 调整嵌入窗口大小
        protected override void OnWindowPositionChanged(Rect rcBoundingBox)
        {
            base.OnWindowPositionChanged(rcBoundingBox);

            if (_targetHwnd != IntPtr.Zero)
            {
                Win32.MoveWindow(
                    _targetHwnd,
                    0,
                    0,
                    (int)rcBoundingBox.Width,
                    (int)rcBoundingBox.Height,
                    true
                );
            }
        }

        // 处理焦点切换
        protected override void OnGotFocus(RoutedEventArgs e)
        {
            base.OnGotFocus(e);
            if (_targetHwnd != IntPtr.Zero)
            {
                Win32.SetFocus(_targetHwnd);
            }
        }

        private static Process StartProcess(string exePath)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo(exePath)
                {
                    UseShellExecute = true,
                    CreateNoWindow = false
                },
                EnableRaisingEvents = true
            };

            process.Start();
            return process;
        }

        private static IntPtr WaitForTargetWindow(Process process)
        {
            process.WaitForInputIdle();

            // 最多等待10秒
            int attempts = 0;
            while (process.MainWindowHandle == IntPtr.Zero && attempts < 100)
            {
                Thread.Sleep(100);
                process.Refresh();
                attempts++;
            }

            if (process.MainWindowHandle == IntPtr.Zero)
            {
                throw new ApplicationException("无法获取目标窗口句柄");
            }
            return process.MainWindowHandle;
        }

        private static void MakeWindowChild(IntPtr hwnd)
        {
            // 获取当前样式
            int style = Win32.GetWindowLong(hwnd, Win32.GWL_STYLE);
            // 新样式
            int newStyle = (style | unchecked((int)Win32.WS_CHILD) | unchecked((int)Win32.WS_VISIBLE))
                & ~(unchecked((int)Win32.WS_POPUP) |
                unchecked((int)Win32.WS_CAPTION) |
                unchecked((int)Win32.WS_THICKFRAME) |
                unchecked((int)Win32.WS_MINIMIZEBOX) |
                unchecked((int)Win32.WS_MAXIMIZEBOX));
            // 应用新样式
            _ = Win32.SetWindowLong(hwnd, Win32.GWL_STYLE, newStyle);
            // 强制窗口重绘以应用样式
            Win32.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0, 0, 0, 0,
                unchecked((int)Win32.SWP_NOMOVE) |
                unchecked((int)Win32.SWP_NOSIZE) |
                unchecked((int)Win32.SWP_NOZORDER) |
                unchecked((int)Win32.SWP_FRAMECHANGED)
            );
        }

        private static void RestoreWindowStyle(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;

            // 移除WS_CHILD样式
            int style = Win32.GetWindowLong(hwnd, Win32.GWL_STYLE);
            _ = Win32.SetWindowLong(hwnd, Win32.GWL_STYLE, style & ~unchecked((int)Win32.WS_CHILD));
            // 强制重绘
            Win32.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0, 0, 0, 0,
                unchecked((int)Win32.SWP_NOMOVE) |
                unchecked((int)Win32.SWP_NOSIZE) |
                unchecked((int)Win32.SWP_NOZORDER) |
                unchecked((int)Win32.SWP_FRAMECHANGED)
            );
        }
    }
}
