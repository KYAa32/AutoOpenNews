using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Toolkit.Uwp.Notifications;

namespace AutoPlayCCTVNews_VirtualMouse
{
    class Program
    {
        // Windows API声明（虚拟鼠标核心）
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref Point lpPoint);
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        // 消息常量（虚拟鼠标事件）
        private const uint WM_LBUTTONDOWN = 0x0201;  // 左键按下
        private const uint WM_LBUTTONUP = 0x0202;    // 左键释放
        private const int MK_LBUTTON = 0x0001;       // 左键按下标志

        // 矩形结构（屏幕坐标）
        private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }



        public class IniFileReader
        {
            // 导入Windows API函数（读取INI文件字符串）
            [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
            private static extern int GetPrivateProfileString(
                string lpAppName,        // 节名（Section）
                string lpKeyName,        // 键名（Key）
                string lpDefault,        // 默认值（若键不存在时返回）
                StringBuilder lpReturnedString, // 存储结果的字符串
                int nSize,               // 结果字符串的最大长度
                string lpFileName        // INI文件路径
            );

            // 导入Windows API函数（读取INI文件整数）
            [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
            private static extern int GetPrivateProfileInt(
                string lpAppName,        // 节名（Section）
                string lpKeyName,        // 键名（Key）
                int nDefault,            // 默认值（若键不存在时返回）
                string lpFileName        // INI文件路径
            );

            private readonly string _filePath;

            /// <summary>
            /// 初始化INI文件读取器
            /// </summary>
            /// <param name="filePath">INI文件的完整路径</param>
            public IniFileReader(string filePath)
            {
                _filePath = filePath;
            }

            /// <summary>
            /// 读取INI文件中的字符串值
            /// </summary>
            /// <param name="section">节名（如[Settings]）</param>
            /// <param name="key">键名（如ServerIP）</param>
            /// <param name="defaultValue">默认值（键不存在时返回）</param>
            /// <returns>读取到的字符串，若失败返回默认值</returns>
            public string ReadString(string section, string key, string defaultValue = "")
            {
                var sb = new StringBuilder(256); // 初始化字符串缓冲区
                GetPrivateProfileString(section, key, defaultValue, sb, sb.Capacity, _filePath);
                return sb.ToString();
            }

            /// <summary>
            /// 读取INI文件中的整数值
            /// </summary>
            /// <param name="section">节名（如[Settings]）</param>
            /// <param name="key">键名（如Port）</param>
            /// <param name="defaultValue">默认值（键不存在时返回）</param>
            /// <returns>读取到的整数，若失败返回默认值</returns>
            public int ReadInt(string section, string key, int defaultValue = 0)
            {
                return GetPrivateProfileInt(section, key, defaultValue, _filePath);
            }


            static async Task Main(string[] args)
            {
                Console.WriteLine("=== 央视影音自动播放新闻 ===");
                // 1. 央视影音路径（替换为实际路径）
                // 初始化INI读取器（指定文件路径）
                var iniReader = new IniFileReader(@"./AutoOpenNews.ini");

                // 读取字符串
                string file_path = iniReader.ReadString("settings", "file_path", "0");
                string appPath = @file_path;
                Console.WriteLine($"应用名称：{appPath}");
                // 2. 相对窗口左上角的坐标
                int newsBtnRelPosX = iniReader.ReadInt("point", "newsBtnRelPosX", 60);
                int newsBtnRelPosY = iniReader.ReadInt("point", "newsBtnRelPosY", 180);
                int playBtnRelPosX = iniReader.ReadInt("point", "playBtnRelPosX", 280);
                int playBtnRelPosY = iniReader.ReadInt("point", "playBtnRelPosY", 480);
                Point newsBtnRelPos = new Point(newsBtnRelPosX, newsBtnRelPosY);   // 新闻选项坐标
                Point playBtnRelPos = new Point(playBtnRelPosX, playBtnRelPosY);  // 播放按钮坐标
                //定时打开
                int show = iniReader.ReadInt("settings", "show", 1);
                IntPtr handle = GetConsoleWindow();
                ShowWindow(handle, show); // 隐藏窗口
                int time1 = iniReader.ReadInt("settings", "time1", 11);
                int time2 = iniReader.ReadInt("settings", "time2", 55);
                // 计算当前时间到11:55的等待时间
                DateTime targetTime = DateTime.Today.AddHours(time1).AddMinutes(time2);
                // 如果今天的11:55已过，则等待到明天
                if (DateTime.Now > targetTime)
                    targetTime = targetTime.AddDays(1);

                TimeSpan waitTime = targetTime - DateTime.Now;
                Console.WriteLine($"等待 {waitTime.TotalMinutes} 分钟后执行...");

                // 等待到指定时间
                Thread.Sleep(waitTime);

                new ToastContentBuilder()
                    .AddText("10秒后自动打开新闻")
                    .SetToastDuration(ToastDuration.Long)
                    .Show();
                Thread.Sleep(10000);
                Console.WriteLine("启动央视影音...");
                IntPtr mainWndHandle = LaunchAppAndGetHandle(appPath, "央视影音");
                if (mainWndHandle == IntPtr.Zero)
                {
                    Console.WriteLine("启动失败或未找到窗口");
                    Console.ReadKey();
                    return;
                }
                Console.WriteLine($"窗口句柄：0x{mainWndHandle.ToString("X")}");

                // 等待程序加载
                Console.WriteLine("等待页面加载...");
                Thread.Sleep(5000);

                // 点击“新闻”选项
                Console.WriteLine("虚拟点击「新闻」选项...");
                if (!VirtualClick(mainWndHandle, newsBtnRelPos))
                {
                    Console.WriteLine("点击「新闻」失败");
                    Console.ReadKey();
                    return;
                }

                // 等待新闻页面加载
                Thread.Sleep(3000);

                // 虚拟点击播放按钮
                Console.WriteLine("虚拟点击播放按钮...");
                if (!VirtualClick(mainWndHandle, playBtnRelPos))
                {
                    Console.WriteLine("点击播放按钮失败");
                    Console.ReadKey();
                    return;
                }

                Console.WriteLine("操作完成，已通过虚拟鼠标自动播放新闻！");
                Console.ReadKey();
            }

            /// <summary>启动程序并获取窗口句柄</summary>
            private static IntPtr LaunchAppAndGetHandle(string appPath, string windowTitle)
            {
                try
                {
                    var process = System.Diagnostics.Process.Start(appPath);
                    if (process == null) return IntPtr.Zero;

                    // 循环查找窗口
                    IntPtr hWnd;
                    do
                    {
                        hWnd = FindWindow(null, windowTitle);
                        Thread.Sleep(300);
                    } while (hWnd == IntPtr.Zero);

                    return hWnd;
                }
                catch { return IntPtr.Zero; }
            }

            /// <summary>虚拟点击（发送窗口消息，不移动物理鼠标）</summary>
            /// <param name="hWnd">目标窗口句柄</param>
            /// <param name="relPos">相对窗口左上角的坐标（客户区）</param>
            private static bool VirtualClick(IntPtr hWnd, Point relPos)
            {
                // 1. 计算客户区坐标
                Point clientPos = relPos;

                // 2. 构造坐标参数（Windows消息中坐标用16位整数表示，高16位Y，低16位X）
                int lParam = (clientPos.Y << 16) | (clientPos.X & 0xFFFF);

                // 3. 发送左键按下消息
                SendMessage(hWnd, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, (IntPtr)lParam);
                Thread.Sleep(50);  // 模拟按下延迟

                // 4. 发送左键释放消息
                SendMessage(hWnd, WM_LBUTTONUP, IntPtr.Zero, (IntPtr)lParam);
                Thread.Sleep(100);

                return true;
            }
        }
    }
}