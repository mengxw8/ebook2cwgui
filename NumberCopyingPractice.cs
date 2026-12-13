using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Text;
using CW.morse;
using Microsoft.VisualBasic.Devices;
using NAudio.SoundFont;
using NAudio.Wave;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Media;
using System.Numerics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using System.Xml;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace CW
{
    public partial class NumberCopyingPractice : Form
    {
        private readonly InputLanguageScope inputLanguageScope = new();

        //[DllImport("user32.dll")]
        //static extern long LoadKeyboardLayout(string pwszKLID, uint Flags);
        [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr LoadKeyboardLayoutA(string pwszKLID, uint Flags);
        private  Dictionary<char, string> keys = new Dictionary<char, string>[] { Constant.alphabet, Constant.shortNumber5 , Constant.symbol }.SelectMany(disc => disc).ToDictionary(
group => group.Key,
group => group.Value // 取最后一个值（覆盖冲突键）
);

        private readonly MorsePlayer morsePlayer;
        private readonly WaveOutEvent waveOut = new();
        private Action<string>? groupPlaybackHandler;
        private int answerPlaybackGeneration;
        private int playedAnswerGroup = -1;
        private int playbackGroupCount;
        private int playbackHeaderGroupCount;
        private string playbackAnswerBody = "";
        private MatchCollection? playbackAnswerGroups;
        private Match? highlightedAnswerGroup;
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

        /// <summary>初始化数字听抄窗口、播放器和高亮计时器。</summary>
        /// <returns>无返回值。</returns>
        public NumberCopyingPractice()
        {
            InitializeComponent();
            //不允许息屏
            SystemSleep.PreventForCurrentThread();
            //输入法切换为英文
            LoadKeyboardLayoutA(Constant.EnglishKeyboardLayout, 1);

            ClearAnswer();
            //使用自定义字体
            byte[] fontData = Properties.Resources.consola;
            IntPtr fontPtr = Marshal.AllocCoTaskMem(fontData.Length);
            Marshal.Copy(fontData, 0, fontPtr, fontData.Length);
            PrivateFontCollection pfc = new();
            pfc.AddMemoryFont(fontPtr, fontData.Length);
            var myCustomFont = new Font(pfc.Families[0], 25, FontStyle.Bold);
            answerBox.Font = myCustomFont;
            answerBox.ForeColor = Color.Black;
            answerBox.BackColor = Color.White;
            answerBox.Text = "";
            answerBox.WordWrap = true;
            answerBox.ScrollBars = RichTextBoxScrollBars.Both;
            //初始化播放器
            var morseConfig = MorseConfig.Create((int)speetBox.Value);
            morsePlayer = new MorsePlayer(Convert.ToInt32(toneBox.Value), morseConfig);
            waveOut.Init(morsePlayer);
            timer1.Tick += (_, _) =>
            {
                if (waveOut.PlaybackState == PlaybackState.Stopped ||
                    (playedAnswerGroup >= 0 &&
                     waveOut.PlaybackState == PlaybackState.Playing && !morsePlayer.HasQueuedAudio))
                    StopAnswerTracking();
            };
            NoiseSettingsChanged(this, EventArgs.Empty);
            EnableSnapLayout();
        }

        private Panel? settingsPanel;
        private TableLayoutPanel? rootLayout;
        private int settingsHeight;
        private int settingsContentWidth;
        private bool applyingLayout;

        /// <summary>
        /// 上部设置保持原来的位置和大小。窗口变窄时在设置区内横向滚动，抄收结果只占下面，不能盖住上部。
        /// </summary>
        /// <returns>无返回值。</returns>
        private void EnableSnapLayout()
        {
            AutoSize = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            MinimumSize = new Size(720, 420);

            int left = groupBox1.Left;
            int top = groupBox1.Top;
            var settingsBoxes = new System.Windows.Forms.GroupBox[] { groupBox1, groupBox6, groupBox2, groupBox3, groupBox5 };
            int right = settingsBoxes.Max(box => box.Right);
            settingsContentWidth = right - left + 12;
            int scrollRoom = SystemInformation.HorizontalScrollBarHeight + 28;

            settingsPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Margin = new Padding(0),
            };
            foreach (var box in settingsBoxes)
            {
                var location = box.Location;
                Controls.Remove(box);
                box.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                box.Location = new Point(location.X - left + 4, location.Y - top + 4);
                settingsPanel.Controls.Add(box);
            }
            int contentBottom = settingsBoxes.Max(box => box.Bottom);
            settingsPanel.Controls.Add(new Panel
            {
                Location = new Point(0, contentBottom + 4),
                Size = new Size(10, scrollRoom),
            });
            settingsHeight = contentBottom + 4 + scrollRoom + 4;

            groupBox4.Anchor = AnchorStyles.None;
            groupBox4.Dock = DockStyle.Fill;
            groupBox4.Padding = new Padding(8, 8, 8, 8);
            // Scale 会在父容器 Resize 后继续缩放子控件，交由最终布局按显示区域重新填充。
            answerBox.Dock = DockStyle.Fill;

            rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(8),
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, settingsHeight));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rootLayout.Controls.Add(settingsPanel, 0, 0);
            rootLayout.Controls.Add(groupBox4, 0, 1);
            Controls.Add(rootLayout);

            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(
                Math.Min(Math.Max(right - left + 400, 1560), area.Width - 24),
                Math.Min(settingsHeight + 480, area.Height - 24));

            Resize += (_, _) => KeepAnswerVisible();
            Shown += (_, _) => KeepAnswerVisible();
        }

        /// <summary>调整设置区高度，为下方答案框预留可见空间。</summary>
        /// <returns>无返回值。</returns>
        private void KeepAnswerVisible()
        {
            if (applyingLayout || settingsPanel == null || ClientSize.Height < 100)
                return;

            applyingLayout = true;
            try
            {
                int answerMin = Math.Max(180, answerBox.Font.Height + 96);
                int height = Math.Min(SettingsRowHeight(), Math.Max(160, ClientSize.Height - answerMin));
                if (rootLayout != null && Math.Abs(rootLayout.RowStyles[0].Height - height) > 0.5f)
                    rootLayout.RowStyles[0].Height = height;
            }
            finally
            {
                applyingLayout = false;
            }
        }

        private int SettingsRowHeight()
        {
            int viewWidth = settingsPanel?.ClientSize.Width ?? 0;
            if (viewWidth <= 0)
                viewWidth = Math.Max(0, ClientSize.Width - (rootLayout?.Padding.Horizontal ?? 0));
            bool needsHorizontalScroll = viewWidth < settingsContentWidth;
            int scrollRoom = needsHorizontalScroll ? SystemInformation.HorizontalScrollBarHeight + 16 : 0;
            return settingsHeight + scrollRoom;
        }

        //答案
        string answer = "";
        //上一次播放的音频文件路径
        string lastPath = "";



        private void RadioButton1_CheckedChanged(object sender, EventArgs e)
        {
           keys = new Dictionary<char, string>[] { Constant.alphabet, radioButton1.Checked ? Constant.shortNumber5 : Constant.shortNumber10, Constant.symbol }.SelectMany(disc => disc).ToDictionary(
group => group.Key,
group => group.Value // 取最后一个值（覆盖冲突键）
);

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





        /// <summary>生成或读取报文并启动听抄。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void StartBtn_Click(object sender, EventArgs e)
        {
            startBtn.Enabled = false;
            //生成测试数据
            List<string> words = GetWords();
            if ((words.Count == 0 || words == null) && !radioButton4.Checked)
            {
                startBtn.Enabled = true;
                return;
            }
            StringBuilder answerBuilder = new();
            // 报头和正文、正文和报尾必须以空格分隔，避免自定义标记与数字粘连。
            string messageHeader = NormalizeMessageHeader(msgStartTxb.Text);
            string messageFooter = NormalizeMessageFooter(msgEndTxb.Text);
            if (radioButton3.Checked )
            {
                answerBuilder.Append(AnswerTools.GenerateAnswer(words ?? [], repeatRbtn.Checked, continuousRbtn.Checked, System.Convert.ToInt32(groupNumBox.Value), System.Convert.ToInt32(EachGroup.Value)));
            }

            string messageBody = radioButton3.Checked ? answerBuilder.ToString() : GetAnswerBody();
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                MessageBox.Show("未能生成有效报文，请检查字符选择、词库或新闻来源后重试。", "报文为空", MessageBoxButtons.OK, MessageBoxIcon.Information);
                startBtn.Enabled = true;
                return;
            }

            answerBuilder.Insert(0, messageHeader);
            answerBuilder.Append(messageFooter);
            //自定义报文
            if (radioButton3.Checked)
            {
                answer = answerBuilder.ToString();
                answer = answer.ToLower();
            }
            


            var fileName = DateTime.Now.ToUniversalTime().Ticks;
            lastPath = Constant.TempPath + fileName + ".txt";
            if (!Path.Exists(Path.GetDirectoryName(lastPath)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(lastPath) ?? "");
            }
            //写入临时文件
            File.WriteAllText(lastPath, answer);
            PlayAnswer();
            startBtn.Enabled = true;
        }

        private string BuildImportedMessage(string body)
        {
            return (NormalizeMessageHeader(msgStartTxb.Text)
                + body.Trim()
                + NormalizeMessageFooter(msgEndTxb.Text)).ToLowerInvariant();
        }

        private static string NormalizeMessageHeader(string value)
        {
            string header = value.ToLowerInvariant();
            return header.EndsWith(' ') ? header : header + " ";
        }

        private static string NormalizeMessageFooter(string value)
        {
            string footer = value.ToLowerInvariant();
            return footer.StartsWith(' ') ? footer : " " + footer;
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
                words.AddRange(Constant.number.Keys.Select(item => item.ToString())); 

                
            }

            return words;
        }

        /// <summary>结束播放并打开答案核对窗口。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void SubmitAnswerBtn_Click(object sender, EventArgs e)
        {

            waveOut.Stop();
            morsePlayer.Clean();
            StopAnswerTracking();
            if (answer == "")
            {
                MessageBox.Show("请先开始抄收！");
                return;
            }
            AnswerBoard answerBoard = new(GetAnswerBody(), answerBox.Text);
            answerBoard.ShowDialog();

        }

        /// <summary>停止播放并清空剩余报文和校报。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void StopBtn_Click(object sender, EventArgs e)
        {
            waveOut.Stop();
            morsePlayer.Clean();
            StopAnswerTracking();
        }

        private void ExportBtn_Click(object sender, EventArgs e)
        {
            if (lastPath == "")
            {
                MessageBox.Show("您还尚未生成过报文哦，请生成后重试！");
                return;
            }
            SaveFileDialog saveFileDialog = new()
            {
                Filter = "压缩文件(*.zip)|*.*",
                Title = "保存音频文件和报文到目录",
                FileName = "报文" + Path.GetFileName(lastPath).Replace(".txt", "") + "-" + speetBox.Value + "WPM.zip"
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
                //生成mp3
                var lastMusicPath = lastPath.Replace(".txt", "-" + speetBox.Value + "WMP.mp3");
 
                // 普通音频和校报音频共享当前噪声设置，但分别持有滤波状态。
                int? exportSnr = noiseCheckBox.Checked ? (int)noiseLevel.Value : null;
                int exportFrequency = (int)toneBox.Value;
                var exportConfig = MorseConfig.Create((int)speetBox.Value, waveList.Text);
                var exportPlayer = new MorsePlayer(exportFrequency, exportConfig);
                MorseToMp3.ToMp3(answer, keys, exportConfig, lastMusicPath,
                    exportPlayer.Dit_buff!, exportPlayer.Dah_buff!, exportSnr, exportFrequency);
                // 添加文件到ZIP存档
                //添加音频
                string musicFileName = Path.GetFileName(lastMusicPath);
                archive.CreateEntryFromFile(lastMusicPath, musicFileName);
                //添加报文
                string txtFileName = Path.GetFileName(lastPath);
                archive.CreateEntryFromFile(lastPath.Replace(".mp3", ".txt"), txtFileName);
                //添加校报音频
                if (checkAnswerChb.Checked)
                {
                    var lastCheckMusicPath = lastPath.Replace(".txt", "-" + checkAnserSpeed.Value + "WPM-check.mp3");
                    var config = MorseConfig.Create((int)checkAnserSpeed.Value, waveList.Text);
                    // 只更新导出模板，避免校报导出改变实时播放的速度和波形。
                    exportPlayer.UpdateConfig(config);
                    MorseToMp3.ToMp3(answer, keys, config, lastCheckMusicPath,
                        exportPlayer.Dit_buff!, exportPlayer.Dah_buff!, exportSnr, exportFrequency);
                    string checkFileName = Path.GetFileName(lastCheckMusicPath);
                    archive.CreateEntryFromFile(lastCheckMusicPath, checkFileName);
                }



            }

        }

        private void CheckAnswerChb_CheckedChanged(object sender, EventArgs e)
        {
            if (checkAnswerChb.Checked)
            {
                checkAnserSpeed.Enabled = true;
            }
            else
            {
                checkAnserSpeed.Enabled = false;
            }
        }

        private void ShowAnswerChb_CheckedChanged(object sender, EventArgs e)
        {
            if (showAnswerChb.Checked && answer != "")
            {
                ShowAnswer();
            }
            else
            {
                ResetAnswerHighlight();
            }
        }
        /// <summary>
        /// 展示答案
        /// </summary>
        private void ShowAnswer()
        {

            if (answer != "")
            {
                ResetAnswerHighlight();
                answerBox.Text = GetAnswerBody();
                UpdateAnswerHighlight();
            }
        }

        private void BeginAnswerTracking()
        {
            StopAnswerTracking();
            playbackGroupCount = CountAnswerGroups(answer);
            if (playbackGroupCount == 0) return;

            playbackAnswerBody = NormalizeAnswerLineEndings(GetAnswerBody(out playbackHeaderGroupCount));
            playbackAnswerGroups = Regex.Matches(playbackAnswerBody, @"\S+");
            int generation = answerPlaybackGeneration;
            groupPlaybackHandler = _ =>
            {
                if (IsDisposed || Disposing || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (generation != answerPlaybackGeneration || IsDisposed || Disposing) return;
                        // The checking pass reads the same message again, including its header and footer.
                        playedAnswerGroup = (playedAnswerGroup + 1) % playbackGroupCount;
                        UpdateAnswerHighlight();
                    }));
                }
                catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated)
                {
                }
            };
            morsePlayer.OnGroupPlay += groupPlaybackHandler;
            timer1.Start();
        }

        /// <summary>停止高亮计时并注销当前播放回调。</summary>
        /// <returns>无返回值。</returns>
        private void StopAnswerTracking()
        {
            answerPlaybackGeneration++;
            timer1.Stop();
            if (groupPlaybackHandler != null)
            {
                morsePlayer.OnGroupPlay -= groupPlaybackHandler;
                groupPlaybackHandler = null;
            }
            playedAnswerGroup = -1;
            ResetAnswerHighlight();
        }

        private void UpdateAnswerHighlight()
        {
            ResetAnswerHighlight();
            int bodyIndex = playedAnswerGroup - playbackHeaderGroupCount;
            if (!showAnswerChb.Checked || playbackAnswerGroups == null || bodyIndex < 0 ||
                bodyIndex >= playbackAnswerGroups.Count ||
                NormalizeAnswerLineEndings(answerBox.Text) != playbackAnswerBody)
                return;

            highlightedAnswerGroup = playbackAnswerGroups[bodyIndex];
            SetAnswerGroupBackground(highlightedAnswerGroup, Color.Yellow);
        }

        private void ResetAnswerHighlight()
        {
            if (highlightedAnswerGroup is { } group && group.Index + group.Length <= answerBox.TextLength)
                SetAnswerGroupBackground(group, answerBox.BackColor);
            highlightedAnswerGroup = null;
        }

        private void SetAnswerGroupBackground(Match group, Color background)
        {
            int selectionStart = answerBox.SelectionStart;
            int selectionLength = answerBox.SelectionLength;
            answerBox.Select(group.Index, group.Length);
            answerBox.SelectionBackColor = background;
            answerBox.Select(selectionStart, selectionLength);
            if (selectionLength == 0)
                answerBox.SelectionBackColor = answerBox.BackColor;
        }

        private static int CountAnswerGroups(string text) => Regex.Count(text, @"\S+");

        private static string NormalizeAnswerLineEndings(string text) =>
            text.Replace("\r\n", "\n").Replace('\r', '\n');

        /// <summary>移除控制报头和报尾，并清除边界空白，显示答案不以空格开头。</summary>
        private string GetAnswerBody() => GetAnswerBody(out _);

        private string GetAnswerBody(out int headerGroupCount)
        {
            headerGroupCount = 0;
            string body = answer;
            string header = NormalizeMessageHeader(msgStartTxb.Text);
            string footer = NormalizeMessageFooter(msgEndTxb.Text);
            if (body.StartsWith(header, StringComparison.OrdinalIgnoreCase))
            {
                headerGroupCount = CountAnswerGroups(header);
                body = body[header.Length..];
            }
            if (body.EndsWith(footer, StringComparison.OrdinalIgnoreCase))
                body = body[..^footer.Length];
            return body.Trim();
        }



        private void NumberCopyingPractice_FormClosed(object sender, FormClosedEventArgs e)
        {
            waveOut.Stop();
            morsePlayer.Clean();
            StopAnswerTracking();
            //清除缓存
            if (Path.Exists(Path.GetDirectoryName(Constant.TempPath)))
            {
                Directory.Delete(Path.GetDirectoryName(Constant.TempPath) ?? "", true);
            }
        }
        /// <summary>将建议校报速度限制在控件允许的范围内。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void SpeetBox_ValueChanged(object sender, EventArgs e)
        {
            checkAnserSpeed.Value = Math.Clamp(speetBox.Value + 2, checkAnserSpeed.Minimum, checkAnserSpeed.Maximum);
        }

        private void ClearAnswer()
        {
            ResetAnswerHighlight();
            answerBox.Text = "";

        }
        //清空答案
        private void ClearAnswer_Click(object sender, EventArgs e)
        {
            ClearAnswer();
            showAnswerChb.Checked = false;
        }

        private void PauseBtn_Click(object sender, EventArgs e)
        {
            waveOut?.Pause();
            continuePlayBtn.Enabled = true;
            pauseBtn.Enabled = false;
        }
        /// <summary>从暂停位置继续当前轮次。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void ContinuePlayBtn_Click(object sender, EventArgs e)
        {
            waveOut?.Play();
            continuePlayBtn.Enabled = false;
            pauseBtn.Enabled = true;
        }

        /// <summary>使用当前设置重播上一次报文。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void ResumeBtn_Click(object sender, EventArgs e)
        {
            PlayAnswer();
        }

        /// <summary>按当前设置播放已有报文，启用校报时追加一轮。</summary>
        /// <returns>无返回值。</returns>
        private void PlayAnswer()
        {
            if (string.IsNullOrWhiteSpace(answer)) return;
            waveOut.Stop();
            morsePlayer.Clean();
            morsePlayer.UpdateFrequency((int)toneBox.Value);
            NoiseSettingsChanged(this, EventArgs.Empty);
            string message = answer;
            BeginAnswerTracking();
            morsePlayer.QueuePracticePass(message, keys, (int)speetBox.Value, waveList.Text);
            if (checkAnswerChb.Checked)
                morsePlayer.QueuePracticePass(message, keys, (int)checkAnserSpeed.Value, waveList.Text);

            if (showAnswerChb.Checked) ShowAnswer();
            waveOut.Play();
            pauseBtn.Enabled = true;
            continuePlayBtn.Enabled = false;
            rePlayBtn.Enabled = true;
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

        /// <summary>初始化默认练习模式、波形和校报速度。</summary>
        /// <param name="sender">触发事件的控件。</param>
        /// <param name="e">事件数据。</param>
        /// <returns>无返回值。</returns>
        private void NumberCopyingPractice_Load(object sender, EventArgs e)
        {
            // 获取当前程序集的版本
            Assembly currentAssembly = Assembly.GetExecutingAssembly();
            Version version = currentAssembly.GetName().Version ?? new Version(1, 0, 0, 0);
            this.Text = this.Text + " V" + version;
            radioButton1.Checked = true;
            radioButton3.Checked = true;
            waveList.SelectedIndex = 0;
            SpeetBox_ValueChanged(speetBox, EventArgs.Empty);
        }





        private void RepeatRbtn_CheckedChanged(object sender, EventArgs e)
        {

        }

        // 普通练习、重播和校报共用 morsePlayer，统一在音频读取阶段加噪。
        // 开关和信噪比可在播放中调整；关闭后保留数值，方便下次启用。
        private void NoiseSettingsChanged(object sender, EventArgs e)
        {
            noiseLevel.Enabled = noiseCheckBox.Checked;
            // InitializeComponent 可能触发控件事件，此时播放器尚未创建。
            morsePlayer?.UpdateNoise(noiseCheckBox.Checked, (int)noiseLevel.Value);
        }

        private void ToneBox_ValueChanged(object sender, EventArgs e)
        {
            morsePlayer.UpdateFrequency(Convert.ToInt32(toneBox.Value));
            // 沿用播放器的处理方式：音调变化后重新对准带通中心。
            NoiseSettingsChanged(sender, e);
        }

        private void RadioButton4_CheckedChanged(object sender, EventArgs e)
        {
            //加载本地文件内容
            if (radioButton4.Checked)
            {
                //弹出文件选择框
                OpenFileDialog openImageDialog = new()
                {
                    Filter = "报文文本(*.txt)|*.txt",
                    Multiselect = false//关闭多选
                };


                if (openImageDialog.ShowDialog() == DialogResult.OK)
                {
                    answer = BuildImportedMessage(File.ReadAllText(openImageDialog.FileName));
                    if (showAnswerChb.Checked)
                    {
                        ShowAnswer();
                    }
                }
                else
                {
                    MessageBox.Show("未选择任何文件,试试其他模式吧!");
                    //没有选择文件就自动生成
                    radioButton3.Checked = true;
                    answer = "";

                }
            }
        }

        private void RadioButton3_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton3.Checked)
            {
    

            }
        }

        private void radioButton2_CheckedChanged_1(object sender, EventArgs e)
        {
           keys = new Dictionary<char, string>[] { Constant.alphabet, radioButton1.Checked ? Constant.shortNumber5 : Constant.shortNumber10, Constant.symbol }.SelectMany(disc => disc).ToDictionary(
group => group.Key,
group => group.Value // 取最后一个值（覆盖冲突键）
);
        }

        private void radioButton4_CheckedChanged_1(object sender, EventArgs e)
        {
           
        }
    }
}
