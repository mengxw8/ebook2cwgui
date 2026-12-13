using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CW
{
    public partial class ArticleConvert : Form
    {

        private const string configFileName= "cwConfig.ini"; 
        public ArticleConvert()
        {
            InitializeComponent();
        }
        [DllImport("kernel32.dll")] //写INI
        private static extern long WritePrivateProfileString(string section, string key, string val, string filePath);
        [DllImport("kernel32.dll")] //读INI
        private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal, int size, string filePath);
        /// <summary>
        /// 读取INI文件值
        /// </summary>
        /// <param name="section">节点名</param>
        /// <param name="key">键</param>
        /// <param name="def">未取到值时返回的默认值</param>
        /// <param name="filePath">INI文件完整路径</param>
        /// <returns>读取的值</returns>
        public string Read(string section, string key, string def, string filePath)
        {
            StringBuilder sb = new (1024);
            _ = GetPrivateProfileString(section, key, def, sb, 1024, filePath);
            return sb.ToString();
        }
        /// <summary>
        /// 写INI文件值
        /// </summary>
        /// <param name="section">欲在其中写入的节点名称</param>
        /// <param name="key">欲设置的项名</param>
        /// <param name="value">要写入的新字符串</param>
        /// <param name="filePath">INI文件完整路径</param>
        /// <returns>非零表示成功，零表示失败</returns>
        public long Write(string section, string key, string value, string filePath)
        {

            return WritePrivateProfileString(section, key, value, filePath);
        }

        private void LinkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {

            // 当链接文本被点击时触发的事件
            // 在这里执行你希望的操作，比如打开一个链接或执行一些特定的任务
            System.Diagnostics.Process.Start(new ProcessStartInfo("https://fkurz.net/ham/ebook2cw.html") { UseShellExecute = true });

        }

        private void InputFilePathBtn_Click(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new() {
                Multiselect = false,//该值确定是否可以选择多个文件
                Title = "请选择文件",
                Filter = "文本文件(*.txt)|*.txt",
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {

                inputFilePathTxb.Text = dialog.FileName;

            }
        }

        private void OutputFilePathBtn_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog dialog = new() {
                Description = "请选择输出文件夹"
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                outputFilePathTxb.Text = dialog.SelectedPath;


            }
        }

        /// <summary>校验转换设置并异步调用 ebook2cw。</summary>
        /// <param name="sender">开始转换按钮。</param>
        /// <param name="e">点击事件数据。</param>
        /// <returns>无返回值，转换结果显示在提示框中。</returns>
        private async void ConvertBtn_Click(object sender, EventArgs e)
        {
            //校验数据
            //校验输入文件
            var inputFile = inputFilePathTxb.Text;
            if (!File.Exists(inputFile))
            {
                MessageBox.Show("待转换文件不正确,请重新选择！");
                return;
            }
            //校验输出目录
            var outPath = outputFilePathTxb.Text;
            if (!Directory.Exists(outPath))
            {
                //创建文件夹
                try
                {
                    Directory.CreateDirectory(outPath);
                }
                catch (Exception)
                {
                    MessageBox.Show("文件输出路径不正确,请重新选择！");
                    return;
                }
            }


            var args = new Dictionary<string, string>
            {
                { "q", "1" }
            };


            //分隔符
            var separator = separatorTxb.Text;
            if (separator != "")
            {
                args.Add("c", separator);
            }
            else {
                args.Add("c", "-");
            }
            //速度
            var speed = speedTxb.Value;
            args.Add("w" , speed.ToString());
            //eff. Speed
            var effSpeed=effSpeedTxb.Value;
            if (effSpeed != 0) {
                args.Add("e", effSpeed.ToString());
            }
            //额外字间距
           var extraSpace= extraSpaceTxb.Value;
            if (extraSpace != 0) {
                args.Add("W" , extraSpace.ToString());
            }


            //频率
            var tone=toneTxb.Value;
            args.Add("f" , tone.ToString());
            //波形
          var waveformType=   waveform.SelectedIndex;
            args.Add("T" , waveformType.ToString());


            //输出信息
            var fileName= fileNameTxb.Text;
            if (fileName != "") {
                args.Add("o" , outPath+"\\"+fileName);
            }

            //作者

           var author=   authorTxb.Text;
            if (author != "")
            {
                args.Add("a" , author);
            }
            var title = titleTxb.Text;
            if (title != "")
            {
                args.Add("t" , title);
            }
            else {
                args.Add("t" ,fileName);
            }

            var comment = commentTxb.Text;
            if (comment != "")
            {
                args.Add("k" , comment);
            }

           var year= dateTxb.Text;
            if (year != "")
            {
                args.Add("y" , year);
            }
            //输出文件类型
            var fileFormatType=fileFormat.SelectedIndex;
            if (fileFormatType != 0) {
                args.Add("O","");
            }


            var wordsLimit= wordsLimitTxb.Value;
            if (wordsLimit > 0) {
                args.Add("l", wordsLimit.ToString());
            }

            var timeLimit = timeLimitTxb.Value;
            if (timeLimit > 0)
            {
                args.Add("d", timeLimit.ToString());
            }
            //禁止重新设置速度的时候使用 - Q选项
            if (!resetSpeedCbx.Checked)
            {
                args.Add("n","");
            }
            else {
                var qrqValue = QRQ.Value;
                if (qrqValue != 0)
                {
                    args.Add("Q" , qrqValue.ToString());
                }
            }
            



            if (disableBtCbx.Checked)
            {
                args.Add("p","");
            }
            var startInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(AppContext.BaseDirectory, "ebook2cw.exe"),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            // 由运行库转义每个参数，避免路径、元数据或附加选项被合并成一个参数。
            foreach (var pair in args)
            {
                startInfo.ArgumentList.Add("-" + pair.Key);
                if (pair.Value.Length > 0)
                    startInfo.ArgumentList.Add(pair.Value);
            }
            var error = AppendExtraOptions(parametersTxb.Text, args.Keys, startInfo.ArgumentList);
            if (error != null)
            {
                MessageBox.Show(this, error, "附加参数", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                parametersTxb.Focus();
                return;
            }
            startInfo.ArgumentList.Add(inputFile);

            ConvertBtn.Enabled = false;
            try
            {
                var conversion = await ExternalProcess.RunAsync(startInfo);
                string result = conversion.Output;
                if (conversion.ExitCode != 0)
                {
                    MessageBox.Show("配置错误，转换失败，请检查！");
                    return;
                }

                if (result != "")
                {
                    string[] lines = result.Split(new string[] { Environment.NewLine }, StringSplitOptions.None);
                    if (lines.Length >= 2)
                    {
                        int startIndex = lines.Length - 3;
                        result = string.Join(Environment.NewLine, lines.Skip(startIndex));
                    }
                    
                    if (result.Contains("Error:") )
                    {
                        MessageBox.Show("配置错误，转换失败，请检查！");
                    }
                    else
                    {
                        var data = lines.Length >= 3 ? lines[^3].Split(":") : Array.Empty<string>();
                        if (data.Length == 3)
                        {
                            MessageBox.Show("转换完成，共计用时" + data[2] + "！");
                            //保存配置文件
                            //saveConfig(args);
                        }
                    }

                }
            }
            catch (TimeoutException ex) {
                MessageBox.Show(ex.Message);
            }
            catch (Exception ) {
                MessageBox.Show("程序错误，请重新下载！");
            }
            finally
            {
                if (!IsDisposed) ConvertBtn.Enabled = true;
            }


        }

        private void SaveConfig(Dictionary<string, string> configs) {
            //写配置
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFileName);
            foreach (var pair in configs)
            {
                if (pair.Value != null) {
                    Write("settings", pair.Key, pair.Value, filePath);
                }
            }         
        }

        /// <summary>解析独立的短选项与可选参数值，兼容首个选项不带短横线的旧写法。</summary>
        /// <param name="text">附加参数文本，含空格的值用双引号包裹。</param>
        /// <param name="configured">界面已设置的选项名，区分大小写。</param>
        /// <param name="arguments">待启动进程的参数列表，失败时调用方丢弃该列表。</param>
        /// <returns>成功时返回 null，否则返回可供显示的错误说明。</returns>
        internal static string? AppendExtraOptions(string text, IEnumerable<string> configured, IList<string> arguments)
        {
            var seen = new HashSet<string>(configured, StringComparer.Ordinal);
            var remaining = text.Trim();
            bool first = true;
            while (remaining.Length > 0)
            {
                var match = System.Text.RegularExpressions.Regex.Match(remaining,
                    "^(-?)([A-Za-z])(?=\\s|$)(?:\\s+(?:\"([^\"]*)\"|((?!-[A-Za-z])[^\\s\"]+)))?(?=\\s|$)");
                if (!match.Success || (!first && match.Groups[1].Length == 0))
                    return "请用空格分隔选项，例如 -b 64 -s 44100，含空格的值请用双引号包裹。";
                var name = match.Groups[2].Value;
                if (!seen.Add(name))
                    return $"参数 -{name} 已设置，请勿重复填写。";
                arguments.Add("-" + name);
                if (match.Groups[3].Success || match.Groups[4].Success)
                    arguments.Add(match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value);
                first = false;
                remaining = remaining[match.Length..].TrimStart();
            }
            return null;
        }

        private void Convert_Load(object sender, EventArgs e)
        {

            //TODO 初始化配置文件
            //初始化控件
            speedTxb.Minimum = 0;
            effSpeedTxb.Minimum = 0;
            extraSpaceTxb.Minimum = 0;
            QRQ.Minimum = 0;
            toneTxb.Minimum = 0;
            toneTxb.Maximum = 99999;
            //默认选中第一个
            waveform.SelectedIndex = 0;
            fileFormat.SelectedIndex=0;
            dateTxb.Text = DateTime.Now.Year.ToString();
            // 获取当前Windows身份
            WindowsIdentity identity = WindowsIdentity.GetCurrent();
            // 从身份中获取用户名
            authorTxb.Text= identity.Name;

            //加载配置文件
            //loadConfig();

        }

        private void LoadConfig() {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFileName);
            if (File.Exists(filePath))
            {
                var outPath=Read("settings", "o", "", filePath);

                //文件存在则恢复配置
                if (outPath != "") {
                    outputFilePathTxb.Text = outPath[..outPath.LastIndexOf('\\')];
                }  
                fileNameTxb.Text = outPath[(outPath.LastIndexOf('\\') + 1)..];
                separatorTxb.Text = Read("settings", "c", "", filePath);

                speedTxb.Value = System.Convert.ToInt32( Read("settings", "w", "20", filePath)) ; 
                effSpeedTxb.Value = System.Convert.ToInt32( Read("settings", "e", "0", filePath)) ; 
                extraSpaceTxb.Value = System.Convert.ToInt32( Read("settings", "W", "0", filePath)) ; 
                QRQ.Value = System.Convert.ToInt32( Read("settings", "Q", "0", filePath)) ; 
                toneTxb.Value = System.Convert.ToInt32( Read("settings", "f", "600", filePath)) ; 
                waveform.SelectedIndex= System.Convert.ToInt32(Read("settings", "T", "0", filePath));
                authorTxb.Text = Read("settings", "a", "", filePath);
                titleTxb.Text = Read("settings", "t", "", filePath);
                commentTxb.Text = Read("settings", "k", "", filePath);
                dateTxb.Text = Read("settings", "y", "", filePath);
                wordsLimitTxb.Value= System.Convert.ToInt32(Read("settings", "l", "0", filePath));
                timeLimitTxb.Value= System.Convert.ToInt32(Read("settings", "d", "0", filePath));




            }
            else
            {
                File.Create(filePath);
            }

        }

        private void SpeedTxb_Leave(object sender, EventArgs e)
        {
            if (speedTxb.Value < 1) {
                speedTxb.Value = 1;
            }
        }
    }
}
