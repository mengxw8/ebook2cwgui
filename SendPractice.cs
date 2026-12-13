using AngleSharp.Dom;
using AngleSharp;
using Microsoft.VisualBasic.Logging;
using NAudio.SoundFont;
using NAudio.Wave;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using System.Xml;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static System.Net.Mime.MediaTypeNames;
using System.Reflection.Emit;
using NAudio.Wave.SampleProviders;
using System.Numerics;
using CW.morse;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace CW
{
    public partial class SendPractice : Form
    {
        private readonly InputLanguageScope inputLanguageScope = new();

        //[DllImport("user32.dll")]
        //static extern long LoadKeyboardLayout(string pwszKLID, uint Flags);
        [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr LoadKeyboardLayoutA([MarshalAs(UnmanagedType.LPStr)] string pwszKLID, uint Flags);
        // 创建 WaveOutEvent 对象来播放音频
        private readonly WaveOutEvent playerWave = new();
        private MorsePlayer? player;
        //当前键类型
        private static KeyType keyType;

        //发报声音
        private SineWaveProvider? sineWaveProvider;
        private readonly SendingTimingAnalyzer timingAnalyzer = new();
        private WaveOutEvent transmitWave = new();
        //用来记录发报的时长
        private readonly Queue<double> audioRecordQueue = new();


        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                base.OnFormClosed(e);
            }
            finally
            {
                inputLanguageScope.Dispose();
            }
        }

        /// <summary>初始化拍发控件和输入环境。无参数，无返回值。</summary>
        public SendPractice()
        {
            InitializeComponent();
            PracticeButtonLayout.UseCompactHeight(
                startBtn, submitAnswerBtn, exportBtn, clearAnswerBtn,
                pauseBtn, continuePlayBtn, rePlayBtn, stopBtn);
            answerLabels.AddRange([answerLbl1, answerLbl2, answerLbl3, answerLbl4, answerLbl5, answerLbl6]);
            inputList.AddRange([replicationBox1, replicationBox2, replicationBox3, replicationBox4, replicationBox5, replicationBox6]);
            // Scale 会先改变窗体尺寸，再缩放子控件。等布局恢复后统一计算最终边界。
            Layout += PracticeLayoutChanged;
            UpdatePracticeLayout();
            timer2.Interval = 20; // 界面最多每秒刷新 50 次，给音频线程留出调度时间。
            sendBtn.MouseCaptureChanged += (_, _) =>
            {
                if (!sendBtn.Capture) { isDraw = false; sineWaveProvider?.SetKey(false); timingAnalyzer.Release(); }
            };
            //不允许息屏
            SystemSleep.PreventForCurrentThread();
            //输入法切换为英文
            LoadKeyboardLayoutA(Constant.EnglishKeyboardLayout, 1);


        }
        // 导入 timeSetEvent, timeKillEvent 和 MMRESULT 枚举
        //private const uint TIME_KILL_EVENT = 0;
        private const uint TIME_PERIODIC = 1;
        //定时器分辨率，1ms级别
        private const uint TIMER_RESOLUTION = 1;
        // 获取开始计数值
        [LibraryImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool QueryPerformanceCounter(out long lpPerformanceCount);
        // 获取性能计数器频率
        [LibraryImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool QueryPerformanceFrequency(out long lpFrequency);
        [LibraryImport("winmm.dll", SetLastError = true)]
        private static partial uint timeSetEvent(
            uint uDelay,
            uint uResolution,
            TimerCallback lpTimeFunc,
            UIntPtr dwUser,
            uint fuEvent);


        private uint drawingTimerId;
        private TimerCallback? drawingCallback;
        [LibraryImport("winmm.dll")]
        private static partial uint timeKillEvent(uint id);

        //是否在绘制中
        private static bool isDraw = false;
        //当前按下的是哪个
        private static MouseButtons pressMouseButton = MouseButtons.Left;
        private static int drawCount = 0;
        //空闲绘制的长度,词间隔
        private static int blankWidth = 42;
        private static int DiLength = 0;
        private static int DaLength = 0;
        //字间隔
        private static int keyWidth = 18;
        //是否空闲
        private static int wait = blankWidth + 1;
        //每次绘制的宽度
        private readonly static int drawWidth = 1;
        //可视化用来显示的字体
        private readonly static System.Drawing.Font font = new("Arial‌", 8, FontStyle.Regular, GraphicsUnit.Point);
        // 回调函数的委托类型
        private delegate void TimerCallback(UIntPtr uTimerID, UIntPtr uMsg, UIntPtr dwUser, UIntPtr dw1, UIntPtr dw2);
        //定义当前工作的模式，0分组数字，1分组字母，2分组字母数字，3英语文章
        private static WorkingMode mode = WorkingMode.None;
        //答案
        string answer = "";
        //上一次播放的音频文件路径
        string lastBookPath = "";
        //用来装生成的图形
        private readonly ConcurrentQueue<Bitmap> bitmapQueue = new(); // 双缓冲队列
        //用来装敲过的莫尔斯电码字符
        private readonly ConcurrentQueue<char> codeQueue = new();
        //用来装解析出来的答案
        private readonly ConcurrentQueue<char> inputQueue = new();
        private readonly StringBuilder inputBuilde = new();
        //当前帧
        private readonly object bitmapLock = new();
        private Bitmap? bitmap;
        //是否严格解析
        private static bool isStrict = false;
        //用来显示参考文本的label
        private readonly List<System.Windows.Forms.Label> answerLabels = new(6);
        private readonly List<System.Windows.Forms.RichTextBox> inputList = new(6);

        //用来标记高精度定时器是否执行过
        private static volatile bool isThrob = false;


        private void RadioButton1_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.Number;

            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;

            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (var k in Constant.number.Keys)
            {
                eqBox.Items.Add(k);
                neBox.Items.Add(k);
            }
        }
        private void RadioButton2_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.Alphabet;
            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;


            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (var k in Constant.alphabet.Keys)
            {
                eqBox.Items.Add(k);
                neBox.Items.Add(k);
            }
        }
        private void RadioButton3_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.AlphabetAndNumber;

            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;


            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (var k in Constant.number.Keys)
            {
                eqBox.Items.Add(k);
                neBox.Items.Add(k);
            }
            foreach (var k in Constant.alphabet.Keys)
            {
                eqBox.Items.Add(k);
                neBox.Items.Add(k);
            }
        }

        private void RadioButton5_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.Symbol;
            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;


            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (var k in Constant.symbol.Keys)
            {
                eqBox.Items.Add(k);
                neBox.Items.Add(k);
            }
        }
        private void RadioButton4_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.Article;
            //英文文章
            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;


            //加载文章列表
            // 确保路径是目录并且存在
            if (!Directory.Exists(Constant.ArticlePath))
            {
                MessageBox.Show("没有可供的选择文章!");
                return;
            }

            List<string> files = new(Directory.GetFiles(Constant.ArticlePath, "*.txt", SearchOption.TopDirectoryOnly));
            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (string file in files)
            {
                string fileNmae = file.Replace(Constant.ArticlePath, "");
                eqBox.Items.Add(fileNmae);
                neBox.Items.Add(fileNmae);
            }

        }
        //新闻
        private void RadioButton6_CheckedChanged(object sender, EventArgs e)
        {
            mode = WorkingMode.News;
            eqRbtn.Enabled = true;
            neRbtn.Enabled = true;

            //填充值
            eqBox.Items.Clear();
            neBox.Items.Clear();
            foreach (string type in Constant.newsType.Keys)
            {
                eqBox.Items.Add(type);
                neBox.Items.Add(type);
            }

        }
        //随机单词
        private void RadioButton8_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton2_CheckedChanged(sender, e);
            mode = WorkingMode.Word;
        }


        //生成报文并播放
        private  void StartBtn_Click(object sender, EventArgs e)
        {
            startBtn.Enabled = false;
            inputBuilde.Clear();
            //清空录音
            audioRecordQueue.Clear();
            timingAnalyzer.Reset();
            //生成测试数据
            List<string> words = GetWords();
            if ((words.Count == 0 || words == null) && mode != WorkingMode.Customize)
            {
                startBtn.Enabled = true;
                return;
            }
            StringBuilder answerBuilder = new();
            if (mode == WorkingMode.Number || mode == WorkingMode.Alphabet || mode == WorkingMode.AlphabetAndNumber || mode == WorkingMode.Symbol)
            {
                answerBuilder.Append(AnswerTools.GenerateAnswer(words ?? [], repeatRbtn.Checked, continuousRbtn.Checked, System.Convert.ToInt32(groupNumBox.Value), System.Convert.ToInt32(EachGroup.Value)));

            }
            else if (mode == WorkingMode.Article)
            {
                answerBuilder.Append(ArticleTools.GetArticle(words ?? [], symbolsChb.Checked, System.Convert.ToInt32(groupNumBox.Value)));
            }
            else if (mode == WorkingMode.News)
            {
                //检查网络
                if (newspapers.HttpRequestUtil.GetWebRequest("https://www.cgtn.com/subscribe/rss/section/china.xml") == "")
                {
                    MessageBox.Show("当前网络不通畅，请试试其他模式吧！");
                    startBtn.Enabled = true;
                    return;
                }
                try
                {
                    answerBuilder.Append(NewsPapersTools.GetNewsPapers(words ?? [], System.Convert.ToInt32(groupNumBox.Value), symbolsChb.Checked));
                }
                catch
                {
                    MessageBox.Show("当前网络不通畅，请试试其他模式吧！");
                    startBtn.Enabled = true;
                    return;
                }


            }
            else if (mode == WorkingMode.Word)
            {
                answerBuilder.Append(WordsTools.GenerateWord(words ?? [], System.Convert.ToInt32(groupNumBox.Value)));



            }
            else if (mode == WorkingMode.Customize)
            {

            }

            string messageBody = mode == WorkingMode.Customize ? answer : answerBuilder.ToString();
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                MessageBox.Show("未能生成有效报文，请检查字符选择、词库或新闻来源后重试。", "报文为空", MessageBoxButtons.OK, MessageBoxIcon.Information);
                startBtn.Enabled = true;
                return;
            }

            answerBuilder.Insert(0, Constant.StartString);
            answerBuilder.Append(Constant.EndString);
            if (mode != WorkingMode.Customize)
            {
                answer = answerBuilder.ToString();
                answer = answer.ToLower();
            }


            var fileName = DateTime.Now.ToUniversalTime().Ticks;
            var filePath = Constant.TempPath + fileName + ".txt";
            if (!Path.Exists(Path.GetDirectoryName(filePath)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? "");
            }

            //写入临时文件
            File.WriteAllText(filePath, answer);
            lastBookPath = filePath;

            //显示报文
            ShowAnswer();
            player?.UpdateFrequency(Convert.ToInt32(toneBox.Value));
            //停止播放并清空播放内容
            playerWave.Stop();
            player?.Clean();
            if (bgmCbx.Checked)
            {
                //使用新的速度和频率
                player!.UpdateFrequency(Convert.ToInt32(toneBox.Value));
                player.UpdateConfig( MorseConfig.Create(Convert.ToInt32(speedBox.Value)));
                //开始混音
                player?.AddMorseCode(answer, Constant.allCharCode);
                playerWave.Play();
            }
            //解除封禁
            pauseBtn.Enabled = true;
            rePlayBtn.Enabled = true;
            startBtn.Enabled = true;
        }




        private List<string> GetWords()
        {
            //确定字符范围
            List<string> words = [];


            var isRepeat = repeatRbtn.Checked;
            //同组无重复
            var isContinuous = continuousRbtn.Checked;
            //校验选项是否冲突
            if (eqRbtn.Checked)
            {
                //确定允许的值范围
                var eqList = eqBox.CheckedItems.Cast<string>().ToList();
                if (eqList.Count < 4 && isContinuous)
                {
                    MessageBox.Show("指定的字符数量太少，无法做到同组无重复！");
                    return words;
                }
                if (eqList.Count < 2 && isRepeat)
                {
                    MessageBox.Show("指定的字符数量太少，无法做到同组无连续！");
                    return words;
                }
                words.AddRange(eqList);
            }
            if (neRbtn.Checked)
            {

                List<string> uncheckedItems = [];
                for (int i = 0; i < neBox.Items.Count; i++)
                {
                    if (!neBox.GetItemChecked(i))
                    {
                        uncheckedItems.Add((string)neBox.Items[i]);
                    }
                }
                if (uncheckedItems.Count < 4 && isContinuous)
                {
                    MessageBox.Show("指定的字符数量太少，无法做到同组无重复！");
                    return words;

                }

                if (uncheckedItems.Count < 2 && isRepeat)
                {
                    MessageBox.Show("指定的字符数量太少，无法做到同组无连续！");
                    return words;
                }

                words.AddRange(uncheckedItems);
            }

            if (words.Count == 0)
            {
                switch (mode)
                {
                    case WorkingMode.Number: words.AddRange(Constant.number.Keys.Select(item => item.ToString())); break;
                    case WorkingMode.Alphabet: words.AddRange(Constant.alphabet.Keys.Select(item => item.ToString())); break;
                    case WorkingMode.AlphabetAndNumber: words.AddRange(Constant.numberAndAlphabet.Keys.Select(item => item.ToString())); break;
                    case WorkingMode.Symbol: words.AddRange(Constant.symbol.Keys.Select(item => item.ToString())); break;
                    case WorkingMode.Article: words.AddRange(new List<string>(Directory.GetFiles(Constant.ArticlePath, "*.txt", SearchOption.TopDirectoryOnly)).Select(n => n.Replace(Constant.ArticlePath, "")).ToList()); break;
                    case WorkingMode.News: words.AddRange(Constant.newsType.Keys); break;
                    case WorkingMode.Word: words.AddRange(Constant.alphabet.Keys.Select(item => item.ToString())); break;

                }
            }

            return words;
        }



        private void StopBtn_Click(object sender, EventArgs e)
        {
            player?.Clean();
            timer1.Stop();
        }
        /// <summary>
        /// 导出
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ExportBtn_Click(object sender, EventArgs e)
        {
            if (lastBookPath == "")
            {
                MessageBox.Show("您还尚未生成过报文哦，请生成后重试！");
                return;
            }
            SaveFileDialog saveFileDialog = new()
            {
                Filter = "压缩文件(*.zip)|*.*",
                Title = "保存音频文件和报文到目录",
                FileName = "拍发报文" + Path.GetFileName(lastBookPath).Replace(".txt", "") + "-" + speedBox.Value + "wpm.zip",
            };

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                if (File.Exists(saveFileDialog.FileName))
                {
                    File.Delete(saveFileDialog.FileName);
                }
                //打包文件
                using FileStream zipToOpen = new(saveFileDialog.FileName, FileMode.Create);

                // 创建ZIP存档
                using ZipArchive archive = new(zipToOpen, ZipArchiveMode.Create);

                // 添加文件到ZIP存档
                //添加音频
                string musicFileName = lastBookPath.Replace(".txt", ".mp3");                
                MorseToMp3.ToMp3(answer, Constant.allCharCode,  MorseConfig.Create( Convert.ToInt32(speedBox.Value) ), musicFileName,  player!.Dit_buff!, player.Dah_buff!);
                archive.CreateEntryFromFile( musicFileName, Path.GetFileName(lastBookPath).Replace(".txt", ".mp3"));
                //添加报文
                string txtFileName = Path.GetFileName(lastBookPath);
                archive.CreateEntryFromFile(lastBookPath, txtFileName);
                //如果是选择了录音的，则生成自己刚刚拍发的这段内容
                if (recordingChb.Checked && audioRecordQueue.Count > 0)
                {
                    //生成拍发音频文件名
                    var outFileName = lastBookPath.Replace(".txt", "") + "-" + sendSpeedTxb.Text + "wpm拍发.mp3";
                    MorseToMp3.ToMp3([.. audioRecordQueue], outFileName, player.WaveFormat, Convert.ToInt32(sendToneBox.Text));
                    audioRecordQueue.Clear();
                    archive.CreateEntryFromFile(outFileName, Path.GetFileName(lastBookPath).Replace(".txt", "") + "-" + sendSpeedTxb.Text + "wpm拍发.mp3");

                }


            }

        }



        private void Timer1_Tick(object sender, EventArgs e)
        {


        }

        private void CopyingPractice_FormClosed(object sender, FormClosedEventArgs e)
        {
            isDraw = false;
            if (drawingTimerId != 0) { timeKillEvent(drawingTimerId); drawingTimerId = 0; }
            timingAnalyzer.Release();

            //清除缓存
            if (lastBookPath != null && Path.Exists(Path.GetDirectoryName(lastBookPath)))
            {
                Directory.Delete(Path.GetDirectoryName(lastBookPath) ?? "", true);
            }
            bitmap?.Dispose();
            bitmap = null;
            while (bitmapQueue.TryDequeue(out var pending)) pending.Dispose();
            visualizedBox.Image?.Dispose();
            visualizedBox.Image = null;
            playerWave?.Stop();
            playerWave?.Dispose();
            transmitWave?.Stop();
            transmitWave?.Dispose();
        }

        private string displayedAnswer = "";
        private List<string> answerLines = [];
        private int lineWidth;

        /// <summary>开始新报文并清空上次输入。无参数，无返回值。</summary>
        private void ShowAnswer()
        {
            displayedAnswer = answer.Replace(Constant.StartString, "").Replace(Constant.EndString, "");
            inputBuilde.Clear();
            rowsPanel.AutoScrollPosition = Point.Empty;
            ReflowMessage();
        }

        /// <summary>按实际字宽分行，超宽单组独占一行。</summary>
        /// <param name="text">待排版的报文或拍发记录。</param>
        /// <param name="reference">对齐组数的原文行，空值表示仅按宽度分行。</param>
        /// <returns>按原顺序保留全部非空组的文本行。</returns>
        private List<string> WrapGroups(string text, List<string>? reference = null)
        {
            List<string> lines = [];
            string line = "";
            int groups = 0;
            foreach (string group in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = line.Length == 0 ? group : line + " " + group;
                bool full = reference != null && lines.Count < reference.Count &&
                    groups >= 1 + reference[lines.Count].Count(c => c == ' ');
                if (line.Length > 0 && (full || MeasureLine(candidate) > lineWidth))
                {
                    lines.Add(line);
                    line = group; // 触发换行的组是下一行的首组。
                    groups = 1;
                }
                else
                {
                    line = candidate;
                    groups++;
                }
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>测量单行文本，保留报文中的 &amp; 字符。</summary>
        /// <param name="line">待测量的文本。</param>
        /// <returns>包含字形边距的像素宽度。</returns>
        private int MeasureLine(string line) => TextRenderer.MeasureText(line, answerLbl1.Font,
            Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;

        /// <summary>根据当前视口重排原文和已有输入。无参数，无返回值。</summary>
        private void ReflowMessage()
        {
            lineWidth = Math.Max(1, rowsPanel.Width - SystemInformation.VerticalScrollBarWidth - LogicalToDeviceUnits(28));
            answerLines = WrapGroups(displayedAnswer);
            ShowInput(inputBuilde.ToString().ToLower());
        }

        /// <summary>逐行显示报文和拍发记录，按需扩展预置的六行。无返回值。</summary>
        /// <param name="inputStr">完整拍发记录。</param>
        private void ShowInput(string inputStr)
        {
            var inputs = WrapGroups(inputStr, answerLines);
            int count = Math.Max(6, Math.Max(inputs.Count, answerLines.Count));
            int gap = LogicalToDeviceUnits(5);
            int height = Math.Max(answerLbl1.Font.Height, replicationBox1.Font.Height) + gap * 2;
            rowsPanel.SuspendLayout();
            try
            {
                while (answerLabels.Count < count)
                {
                    var label = new System.Windows.Forms.Label { Font = answerLbl1.Font, ForeColor = answerLbl1.ForeColor };
                    var box = new RichTextBox { Font = replicationBox1.Font, BorderStyle = BorderStyle.FixedSingle,
                        ScrollBars = RichTextBoxScrollBars.None, BackColor = replicationBox1.BackColor, ForeColor = replicationBox1.ForeColor };
                    answerLabels.Add(label);
                    inputList.Add(box);
                    rowsPanel.Controls.AddRange([label, box]);
                }
                Point origin = rowsPanel.AutoScrollPosition;
                for (int i = 0; i < answerLabels.Count; i++)
                {
                    var label = answerLabels[i];
                    var box = inputList[i];
                    label.Visible = box.Visible = i < count;
                    if (i >= count)
                    {
                        label.Text = box.Text = "";
                        continue;
                    }
                    label.UseMnemonic = false;
                    box.ReadOnly = true;
                    box.WordWrap = false;
                    string source = answerLines.ElementAtOrDefault(i) ?? "";
                    string typed = inputs.ElementAtOrDefault(i) ?? "";
                    int width = Math.Max(lineWidth, Math.Max(MeasureLine(source), MeasureLine(typed))) + gap * 2;
                    int top = origin.Y + i * (height * 2 + gap);
                    label.SetBounds(origin.X + gap, top, width, height);
                    box.SetBounds(origin.X + gap, top + height, width, height);
                    if (label.Text != source) label.Text = source;
                    if (box.Text != typed) box.Text = typed;
                }
            }
            finally { rowsPanel.ResumeLayout(); }
        }

        /// <summary>仅清除拍发记录，保留报文。无参数，无返回值。</summary>
        private void CleanInput()
        {
            inputBuilde.Clear();
            ShowInput("");
        }

        //清空答案
        private void ClearAnswer_Click(object sender, EventArgs e)
        {
            CleanInput();
            timingAnalyzer.Reset();
        }

        private void PauseBtn_Click(object sender, EventArgs e)
        {
            playerWave.Pause();
            continuePlayBtn.Enabled = true;
            pauseBtn.Enabled = false;
        }
        private void ContinuePlayBtn_Click(object sender, EventArgs e)
        {
            if (playerWave != null && playerWave.PlaybackState == PlaybackState.Paused)
            {
                playerWave.Play();
            }
            continuePlayBtn.Enabled = false;
            pauseBtn.Enabled = true;

        }

        private void ResumeBtn_Click(object sender, EventArgs e)
        {
            playerWave.Stop();
            player?.Clean();
            player?.AddMorseCode(answer, Constant.allCharCode);
            playerWave.Play();
        }

        private void NeRbtn_CheckedChanged(object sender, EventArgs e)
        {
            neBox.Enabled = true;
            eqBox.Enabled = false;
        }

        private void EqRbtn_CheckedChanged(object sender, EventArgs e)
        {
            eqBox.Enabled = true;
            neBox.Enabled = false;
        }

        private void CopyingPractice_Load(object sender, EventArgs e)
        {
            // 获取当前程序集的版本
            Assembly currentAssembly = Assembly.GetExecutingAssembly();
            Version version = currentAssembly.GetName().Version ?? new Version(1, 0, 0, 0);
            this.Text = this.Text + " V" + version;
            UpdatePracticeLayout();
            VisualizedBox_SizeChanged(visualizedBox, EventArgs.Empty);
            //初始化声音
            //初始化播放器
            player = new MorsePlayer(Convert.ToInt32(toneBox.Value),  MorseConfig.Create( Convert.ToInt32(speedBox.Value)));
            playerWave.Init(player);
            // 创建 SineWaveProvider
            sineWaveProvider = new(System.Convert.ToDouble(sendToneBox.Text));
            // 将 SineWaveProvider 连接到 WaveOutEvent
            transmitWave?.Dispose();
            transmitWave = new WaveOutEvent();
            transmitWave.DesiredLatency = 60;
            transmitWave.NumberOfBuffers = 3;
            transmitWave.Init(sineWaveProvider);
            transmitWave.Play();
            //默认选中手键
            timingAnalyzer.Reset();
            ordinaryKey.Checked = true;
            keyType = KeyType.Ordinary;
            //初始化定时器
            drawingCallback = TimerProc;
            UIntPtr user = UIntPtr.Zero;
            drawingTimerId = timeSetEvent(
                10, // 每 10ms 更新可视化
                TIMER_RESOLUTION, // 分辨率
                drawingCallback,
                user,
                TIME_PERIODIC | 0x100 // 同步取消回调，关闭窗口后不再访问音频设备
            );

        }

        private void IndividuationRbtn_CheckedChanged(object sender, EventArgs e)
        {
            if (individuationRbtn.Checked == true)
            {
                mode = WorkingMode.Customize;

                eqRbtn.Enabled = false;
                neRbtn.Enabled = false;
                //弹出文件选择框
                OpenFileDialog openImageDialog = new()
                {
                    Filter = "报文(*.txt)|*.txt",
                    Multiselect = false
                };
                if (openImageDialog.ShowDialog() == DialogResult.OK)
                {
                    answer = File.ReadAllText(openImageDialog.FileName);

                }
                else
                {
                    MessageBox.Show("未选择任何文件,试试其他模式吧!");
                    radioButton8.Checked = true;

                }
            }

        }
        /// <summary>
        /// 高精度定时器，主要处理按键按下后的图像绘制
        /// </summary>
        /// <param name="uTimerID"></param>
        /// <param name="uMsg"></param>
        /// <param name="dwUser"></param>
        /// <param name="dw1"></param>
        /// <param name="dw2"></param>
        private void TimerProc(UIntPtr uTimerID, UIntPtr uMsg, UIntPtr dwUser, UIntPtr dw1, UIntPtr dw2)
        {
            if (isDraw || wait <= blankWidth && !isDraw)
            {
                var color = Color.Black;
                if (isDraw)
                {
                    isThrob = true;
                    wait = 0;
                    drawCount++;
                    //如果是自动键，时间到了要自己停
                    if (keyType == KeyType.Auto && pressMouseButton == MouseButtons.Left && drawCount == DiLength)
                    {
                        isDraw = false;
                        sineWaveProvider?.SetKey(false);
                        timingAnalyzer.Release();
                    }
                    else if (keyType == KeyType.Auto && pressMouseButton == MouseButtons.Right && drawCount == DaLength)
                    {
                        isDraw = false;
                        sineWaveProvider?.SetKey(false);
                        timingAnalyzer.Release();
                    }
                }
                else if (wait <= blankWidth && !isDraw)
                {
                    wait++;
                    color = SystemColors.Control;
                }

                char str = ' ';
                //解析字符
                if ((wait == keyWidth || wait > blankWidth) && !isDraw)
                {
                    var sb = new StringBuilder();
                    while (codeQueue.TryDequeue(out char c))
                    {
                        sb.Append(c);
                    }

                    while (sb.Length != 0)
                    {
                        if (Constant.allCode.TryGetValue(sb.ToString(), out str))
                        {
                            break;
                        }
                        sb.Length--;
                    }
                    if (str != ' ')
                    {
                        inputQueue.Enqueue(str);
                    }
                }
                //空闲时间够了，输入一个空格
                if (wait == blankWidth)
                {
                    inputQueue.Enqueue(' ');
                }
                lock (bitmapLock)
                {
                    if (bitmap == null) return;
                    Bitmap map = new(bitmap.Width, bitmap.Height);
                    using (Graphics g = Graphics.FromImage(map))
                    {
                        // 将原图像绘制到新图像中，向左平移指定偏移量
                        g.DrawImage(bitmap, -drawWidth, 0);
                        //水平位置
                        var horizontalPosition = (bitmap.Height / 2) - 10;

                        using (Pen pen = new(color, 5)) // 2是线条的宽度
                        {

                            // 绘制竖线
                            // 参数分别为：x1, y1, x2, y2，表示线条的起点和终点
                            g.DrawLine(pen, bitmap.Width - drawWidth, horizontalPosition, bitmap.Width, horizontalPosition);

                        }
                        //写字
                        if (str != ' ')
                        {
                            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                            // 设置文本要绘制的位置
                            Point position = new(bitmap.Width - 25, horizontalPosition + 15);

                            g.DrawString(str.ToString(), font, Brushes.Black, position);


                        }

                    }
                    bitmap.Dispose();
                    bitmap = map;
                    bitmapQueue.Enqueue((Bitmap)bitmap.Clone());
                }

            }
        }



        long startTime = 0;
        //按下
        private void SendBtn_MouseDown(object sender, MouseEventArgs e)
        {
            // 声音流保持运行，不重复启动设备。
            timingAnalyzer.Press();
            //开始绘制
            isDraw = true;
            isThrob = false;
            pressMouseButton = e.Button;
            drawCount = 0;
            // 开始播放音频
            sineWaveProvider?.SetKey(true);
    
                //记录空白时间
                if (startTime > 0&& recordingChb.Checked)
                {
                    //结束计时
                    QueryPerformanceCounter(out long endTime);
                    QueryPerformanceFrequency(out long lpFrequency);
                    var t = ((endTime - startTime) /(double)lpFrequency) * 1000;
                    audioRecordQueue.Enqueue(t);
                }
            

            //开始计时            
            QueryPerformanceCounter(out startTime);


        }
        //抬起

        private void SendBtn_MouseUp(object sender, MouseEventArgs e)
        {
            isDraw = false;
            //停止播放声音
            sineWaveProvider?.SetKey(false);
            timingAnalyzer.Release();
            //结束计时
            QueryPerformanceCounter(out long endTime);
            QueryPerformanceFrequency(out long lpFrequency);


            if (keyType == KeyType.Ordinary)
            {
                var t = ((endTime - startTime) / (double)lpFrequency) * 1000;
                //记录发报时长
                if (recordingChb.Checked)
                {
                    audioRecordQueue.Enqueue(t);
                    //重新开始记录空白时间
                    QueryPerformanceCounter(out startTime);
                }
                else
                {
                    startTime = 0;
                }

                //有可能出现按下时间非常短的情况，短于10ms,定时器都还来不及触发,所以画面上还没有展示出来
                if (!isThrob)
                {
                    return;
                }
                //暂且认为，比Da短的就是Di
                //严格被勾选则比Di长的都为Da         

                if (t >= System.Convert.ToInt16(sendDaLength.Text) || (isStrict && t > System.Convert.ToInt16(sendDiLength.Text)))
                {
                    codeQueue.Enqueue('-');
                }
                else
                {
                    codeQueue.Enqueue('.');
                }
            }
            else
            {
                if (e.Button == MouseButtons.Left)
                {
                }
                codeQueue.Enqueue(e.Button == MouseButtons.Left ? '.' : '-');
            }
        }
        /// <summary>
        /// 这个定时器的作用就是把队列中的图像刷新到页面上显示
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Timer2_Tick(object sender, EventArgs e)
        {
            // 丢弃过时帧，每次只显示最新波形，避免积压和重复重绘。
            Bitmap? latest = null;
            while (bitmapQueue.TryDequeue(out Bitmap? frame))
            {
                latest?.Dispose();
                latest = frame;
            }
            if (latest != null)
            {
                visualizedBox.Image?.Dispose();
                visualizedBox.Image = latest;
            }

            bool inputChanged = false;
            while (inputQueue.TryDequeue(out char inputChar))
            {
                inputBuilde.Append(inputChar);
                inputChanged = true;
            }
            if (inputChanged)
                ShowInput(inputBuilde.ToString().ToLower());
        }

        private void SnedSpeedTxb_Leave(object sender, EventArgs e)
        {
            var speed = 20;
            try
            {
                speed = System.Convert.ToInt16(sendSpeedTxb.Text);
            }
            catch (Exception)
            {
            }

            if (speed > 99 || speed < 1)
            {
                sendSpeedTxb.Text = "20";
                speed = 20;
            }
            //让背景音量速率保持同步
            speedBox.Text = sendSpeedTxb.Text;
            //计算剩下的值以Paris计
            var config = MorseConfig.Create(speed);
            sendDiLength.Text = config.Di.ToString();
            sendDaLength.Text = config.Da.ToString();
            keyInterval.Text = config.KeystrokeInterval.ToString();
            charInterval.Text = config.WordInterval.ToString();
        }

        private void NumberTxb_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!Char.IsNumber(e.KeyChar) && e.KeyChar != 8)                       //判断输入的字符是否为十进制数字,是否为退格（输入错误可删除）
            {
                e.Handled = true;                               //将事件标记为已处理，否则无效字符会继续填充进去
            }
        }

        private void CharInterval_TextChanged(object sender, EventArgs e)
        {
            try
            {
                var value = (System.Convert.ToInt16(charInterval.Text) / 10);
                wait = value + 1;
                blankWidth = value;
            }
            catch (Exception)
            {
            }
        }
        private void KeyInterval_TextChanged(object sender, EventArgs e)
        {
            try
            {
                keyWidth = (System.Convert.ToInt16(sendDaLength.Text) / 10);
            }
            catch (Exception)
            {
            }
        }

        private void StrictCbx_CheckedChanged(object sender, EventArgs e)
        {
            isStrict = strictCbx.Checked;
        }

        private void SendToneBox_TextChanged(object sender, EventArgs e)
        {
            if (sendToneBox.Text == "")
            {
                sendToneBox.Text = "1";
            }
            // 只更新音调，不重建正在运行的音频设备。
            if (double.TryParse(sendToneBox.Text, out double frequency))
                sineWaveProvider?.SetFrequency(frequency);
        }

        /// <summary>窗口、字体或 DPI 改变后重新布局。无返回值。</summary>
        /// <param name="sender">触发变化的窗体。</param>
        /// <param name="e">布局变化事件数据。</param>
        private void PracticeLayoutChanged(object? sender, EventArgs e) => UpdatePracticeLayout();

        /// <summary>设置区独立滚动，波形和发送键固定在报文上方。无参数，无返回值。</summary>
        private void UpdatePracticeLayout()
        {
            if (WindowState == FormWindowState.Minimized || ClientSize.Width <= 0) return;
            int gap = LogicalToDeviceUnits(5);
            int width = ClientSize.Width - gap * 2;
            settingsPanel.SuspendLayout();
            try
            {
                // 按标签实际右缘排列时值字段，避免缩放后的舍入误差累积。
                speedBox.Left = label1.Right + gap;
                label2.Left = speedBox.Right + gap;
                toneBox.Left = label2.Right + gap;
                bgmCbx.Left = toneBox.Right + gap;
                groupBox3.Width = Math.Max(groupBox8.Width, bgmCbx.Right + gap);
                int x = gap;
                Control[] fields = [label5, sendSpeedTxb, label6, label9, sendDiLength, label8,
                    label11, sendDaLength, label10, label13, keyInterval, label12, label15,
                    charInterval, label14, label17, sendToneBox, label16, strictCbx];
                foreach (var field in fields)
                {
                    field.Left = x;
                    x = field.Right + gap;
                }
                groupBox7.Width = Math.Max(x, timingAnalysisBtn.Right + gap);
                var offset = settingsPanel.AutoScrollPosition;
                groupBox1.Location = new Point(offset.X + gap, offset.Y);
                groupBox2.Location = new Point(groupBox1.Left, groupBox1.Bottom + gap);
                groupBox3.Location = new Point(groupBox1.Right + gap, offset.Y);
                groupBox8.Location = new Point(groupBox3.Left, groupBox3.Bottom + gap);
                groupBox5.Location = new Point(groupBox3.Right + gap, offset.Y);
                groupBox7.Location = new Point(groupBox5.Right + gap, offset.Y);
                int settingsHeight = Math.Max(groupBox8.Bottom, groupBox2.Bottom) - offset.Y + gap;
                if (groupBox7.Right - offset.X > ClientSize.Width) settingsHeight += SystemInformation.HorizontalScrollBarHeight;
                settingsPanel.SetBounds(0, 0, ClientSize.Width, Math.Min(settingsHeight, ClientSize.Height / 2));
            }
            finally { settingsPanel.ResumeLayout(); }

            int waveHeight = Math.Max(Font.Height * 4, sendBtn.Font.Height * 2 + gap);
            int buttonWidth = Math.Min(width / 2, Math.Max(LogicalToDeviceUnits(110), sendBtn.PreferredSize.Width));
            sendBtn.SetBounds(ClientSize.Width - gap - buttonWidth, settingsPanel.Bottom + gap, buttonWidth, waveHeight);
            groupBox6.SetBounds(gap, sendBtn.Top, width - buttonWidth - gap, waveHeight);
            visualizedBox.Bounds = groupBox6.DisplayRectangle;
            int top = sendBtn.Bottom + gap;
            groupBox4.SetBounds(gap, top, width, Math.Max(0, ClientSize.Height - top - gap));
            ReflowMessage();
        }

        /// <summary>根据波形控件尺寸安全替换绘图线程使用的位图。无返回值。</summary>
        /// <param name="sender">波形控件。</param>
        /// <param name="e">大小变化事件数据。</param>
        private void VisualizedBox_SizeChanged(object? sender, EventArgs e)
        {
            Size size = visualizedBox.ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            lock (bitmapLock)
            {
                if (bitmap?.Size == size) return;
                bitmap?.Dispose();
                bitmap = new Bitmap(size.Width, size.Height);
            }
        }

        private void VolumeTrackBar_ValueChanged(object sender, EventArgs e)
        {
            player!.Volume = volumeTrackBar.Value * 0.1f;
        }

        private void OrdinaryKey_CheckedChanged(object sender, EventArgs e)
        {
            if (ordinaryKey.Checked)
            {
                keyType = KeyType.Ordinary;
            }
            else
            {

                keyType = KeyType.Auto;
            }
        }

        private void SendDaLength_TextChanged(object sender, EventArgs e)
        {
            DaLength = Convert.ToInt32(sendDaLength.Text.Trim()) / 10;
        }

        private void SendDiLength_TextChanged(object sender, EventArgs e)
        {
            DiLength = Convert.ToInt32(sendDiLength.Text.Trim()) / 10;
        }



        private void SpeedBox_ValueChanged(object sender, EventArgs e)
        {
            player?.UpdateConfig(MorseConfig.Create(Convert.ToInt32(speedBox.Value)));
        }

        private void ToneBox_ValueChanged(object sender, EventArgs e)
        {
            player?.UpdateFrequency(Convert.ToInt32(toneBox.Value));
        }
        private void TimingAnalysisBtn_Click(object? sender, EventArgs e)
        {
            int speed = int.TryParse(sendSpeedTxb.Text, out int value) ? Math.Max(1, value) : 20;
            using var report = new Form { Text = "拍发时值分析", Size = new Size(850, 600), StartPosition = FormStartPosition.CenterParent };
            var text = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, Font = new System.Drawing.Font("Consolas", 12), Text = timingAnalyzer.Report(speed), WordWrap = false };
            report.Controls.Add(text);
            ThemeManager.Apply(report);
            Trace.WriteLine("打开拍发时值分析报告");
            report.ShowDialog(this);
        }
    }
}
