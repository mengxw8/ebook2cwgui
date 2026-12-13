using AngleSharp.Dom;
using AngleSharp.Text;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CW
{
    public partial class EncodingConfiguration : Form
    {

        // 码表由运行时加载与保存，无需由 WinForms 设计器序列化。
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Dictionary<char, string> Code { get; set; } = Constant.allCharCode;
        //这个是编码的类型，默认是正常编码
        //0默认编码
        //1 短5改
        //2 短10改
        //3 自定义编码
        public int EncodingType = 0;
        public EncodingConfiguration()
        {
            InitializeComponent();            
        }

        public EncodingConfiguration(int EncodingType, Dictionary<char, string>  codes)
        {
            InitializeComponent();
            this.EncodingType = EncodingType;
            this.Code = codes;
        }


        private bool loadingPreset;

        private void DefaultBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (loadingPreset || sender is RadioButton radio && !radio.Checked)
                return;
            var defaultCode =  new Dictionary<char, string>[] { Constant.header, Constant.allCharCode }.SelectMany(disc => disc).ToDictionary(
            group => group.Key,
            group => group.Value
    );
            codeConfigTxb.Text = JsonConvert.SerializeObject(defaultCode
                , Formatting.Indented);
            EncodingType = 0;
        }
        private void Number5Btn_CheckedChanged(object sender, EventArgs e)
        {
            if (loadingPreset || sender is RadioButton radio && !radio.Checked)
                return;
            var defaultCode = new Dictionary<char, string>[] { Constant.header, Constant.shortNumber5, Constant.alphabet, Constant.symbol }.SelectMany(disc => disc).ToDictionary(
            group => group.Key,
            group => group.Value
    );
            codeConfigTxb.Text = JsonConvert.SerializeObject(defaultCode, Formatting.Indented);
            EncodingType = 1;
        }

        private void Number10Btn_CheckedChanged(object sender, EventArgs e)
        {
            if (loadingPreset || sender is RadioButton radio && !radio.Checked)
                return;
            var defaultCode = new Dictionary<char, string>[] { Constant.header, Constant.shortNumber10, Constant.alphabet, Constant.symbol }.SelectMany(disc => disc).ToDictionary(
            group => group.Key,
            group => group.Value
    );
            codeConfigTxb.Text = JsonConvert.SerializeObject(defaultCode, Formatting.Indented);
            EncodingType = 2;

        }

        private void CustomizeBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (loadingPreset || sender is RadioButton radio && !radio.Checked)
                return;
            DefaultBtn_CheckedChanged(sender, e);
            EncodingType = 3;
        }

        /// <summary>校验编辑的码表，只有全部条目有效时才替换当前配置。</summary>
        /// <param name="sender">应用按钮。</param>
        /// <param name="e">点击事件数据。</param>
        /// <returns>无返回值，出错时保留编辑内容。</returns>
        private void SaveBtn_Click(object sender, EventArgs e)
        {
            var error = ParseCodeTable(codeConfigTxb.Text, out var table);
            if (error != null)
            {
                MessageBox.Show(this, error, "编码配置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                codeConfigTxb.Focus();
                return;
            }
            Code = table;
            DialogResult = DialogResult.OK;
        }

        /// <summary>检查 JSON 对象、单字符键和点划编码，兼容省略或留空的报头、报尾。</summary>
        /// <param name="text">编辑器中的 JSON 文本。</param>
        /// <param name="table">解析成功后可供播放和导出使用的码表。</param>
        /// <returns>成功时返回 null，失败时返回中文错误提示。</returns>
        internal static string? ParseCodeTable(string text, out Dictionary<char, string> table)
        {
            table = new();
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(text);
                if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
                    return "码表必须是 JSON 对象，例如 {\"A\":\".-\"}。";
                foreach (var item in document.RootElement.EnumerateObject())
                {
                    if (item.Name.Length != 1 || char.IsWhiteSpace(item.Name[0]) || char.IsControl(item.Name[0]))
                        return $"键“{item.Name}”必须是单个可显示字符。";
                    char key = item.Name[0];
                    if (item.Value.ValueKind != System.Text.Json.JsonValueKind.String)
                        return $"“{key}”的编码必须是字符串。";
                    var code = item.Value.GetString()!;
                    if (string.IsNullOrWhiteSpace(code) && !Constant.header.ContainsKey(key))
                        return $"“{key}”的编码不能为空。";
                    // 播放和导出均将普通空格解释为额外停顿，报头和报尾也可使用。
                    if (code.Any(symbol => symbol is not ('.' or '-' or ' ')))
                        return $"“{key}”的编码只能包含英文点号、短横线和空格。";
                    if (!table.TryAdd(key, code))
                        return $"“{key}”在码表中重复出现。";
                }
            }
            catch (System.Text.Json.JsonException ex)
            {
                return $"JSON 格式错误，请检查第 {ex.LineNumber + 1} 行，字节位置 {ex.BytePositionInLine + 1} 附近的内容。";
            }
            catch (InvalidOperationException)
            {
                // JsonDocument 在读取不完整的 Unicode 转义序列时才会报错。
                return "键名或编码中存在无效的 Unicode 字符。";
            }
            if (!table.Keys.Any(key => !Constant.header.ContainsKey(key)))
                return "请至少填写一个报头和报尾以外的字符编码。";
            foreach (var pair in Constant.header)
                table.TryAdd(pair.Key, pair.Value);
            return null;
        }

        private void EncodingConfiguration_Load(object sender, EventArgs e)
        {
            loadingPreset = true;
            defaultBtn.Checked = EncodingType == 0;
            number5Btn.Checked = EncodingType == 1;
            number10Btn.Checked = EncodingType == 2;
            customizeBtn.Checked = EncodingType == 3;
            loadingPreset = false;

            // 打开已有自定义编码时保留传入的码表，不要被默认模板覆盖。
            if (EncodingType == 3)
            {
                codeConfigTxb.Text = JsonConvert.SerializeObject(Code, Formatting.Indented);
                return;
            }

            if (EncodingType == 1)
                Number5Btn_CheckedChanged(number5Btn, EventArgs.Empty);
            else if (EncodingType == 2)
                Number10Btn_CheckedChanged(number10Btn, EventArgs.Empty);
            else
                DefaultBtn_CheckedChanged(defaultBtn, EventArgs.Empty);
        }
    }
}
