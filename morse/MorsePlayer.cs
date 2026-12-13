using NAudio.Wave;
using CW.morse;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CW
{
    internal class MorsePlayer : WaveProvider16
    {
        private readonly ConcurrentQueue<short> audioQueue = new();
        private readonly ConcurrentQueue<(string Text, MorseConfig? StartConfig)> charQueue = new();
        private readonly int sampleRate;
        private int frequency;
        public float Volume { get; set; }
        private MorseNoise? noise;

        /// <summary>切换噪声或更新 SNR；新实例会重置滤波历史，关闭时用 null 旁路。</summary>
        public void UpdateNoise(bool enabled, int snr)
            => UpdateNoise(enabled, snr, CW.morse.ChannelMode.WhiteNoise);

        public void UpdateNoise(bool enabled, int snr, CW.morse.ChannelMode mode, float strength = 1)
        {
            // UI 线程只替换完整实例，音频线程独占处理状态，避免并发修改滤波系数。
            // 限制滤波中心远离 0 和奈奎斯特频率；此限制不改变实际 CW 音调。
            System.Threading.Volatile.Write(ref noise,
                enabled ? new MorseNoise(snr, sampleRate, Math.Clamp(frequency, 100, sampleRate * 0.45), mode, strength) : null);
        }


        private MorseConfig config;
        //上升沿的采样数
        private int riseTime = 50;
        //下降沿的采样数
        private int fallTime = 50;
        // 单位时间 T 的样本数
        private int dotDuration;
        //点划对应关系
        private Dictionary<char, string>? keys;
  

        //把计算好的结果缓存起来，不用重复计算
        public short[]? Dit_buff { get; set; }
        public short[]? Dah_buff { get; set; }
        private readonly bool InfiniteLength;
        private decimal extraInterval;

        public event Action<string>? OnGroupPlay;

        private volatile bool parsingGroup;

        public bool HasQueuedAudio => parsingGroup || !charQueue.IsEmpty || !audioQueue.IsEmpty;

        /// <summary>
        /// 
        /// 
        /// </summary>
        /// <param name="sampleRate">采样率</param>
        /// <param name="frequency">频率</param>
        /// <param name="amplitude">音量</param>
        /// <param name="config">速度配置</param>
        /// <param name="extraInterval">额外词间隔, ms</param>
        public MorsePlayer(int frequency, MorseConfig config, int sampleRate = 44100, float amplitude = 0.8f, bool infiniteLength = true,decimal extraInterval= decimal.Zero) : base(sampleRate, 2)
        {
            this.sampleRate = sampleRate;
            this.frequency = frequency;
            this.Volume = amplitude;
            this.config = config;
            this.InfiniteLength = infiniteLength;
            this.extraInterval = extraInterval;
            UpdateConfig(config);
            //this.waveFormat = new WaveFormat(sampleRate, 16, 2);  // 双声道格式
        }


        /// <summary>
        /// 更新配置并重新计算时间单位
        /// </summary>
        public void UpdateConfig(MorseConfig newConfig)
        {
            this.config = newConfig;
            this.dotDuration = (sampleRate * config.Di) / 1000; // 转换为样本数
            this.riseTime = Math.Min(50, dotDuration / 2);
            this.fallTime = Math.Min(50, dotDuration / 2);

            //this.dotDuration -= riseTimeDuration;
            //this.dotDuration -= fallTimeDuration;
            //计算波形
            Dit_buff = new short[dotDuration];
            Dah_buff = new short[dotDuration * 3];


            GenerateDitBuffer();
            GenerateDahBuffer();

        }
        private void GenerateDitBuffer()
        {
            Dit_buff = new short[dotDuration];
            for (int i = 0; i < dotDuration; i++)
            {
                double sample =
                config.Waveform switch
                {
                    "正弦波" =>
                        Math.Sin(2 * Math.PI * frequency * i / sampleRate),
                    "锯齿波" => ((1.0 * frequency * i / sampleRate) - Math.Floor(1.0 * frequency / sampleRate)) - 0.5,
                    "方波" => Math.Ceiling(Math.Sin(2 * Math.PI * frequency * i / sampleRate)) - 0.5,
                    _ => Math.Sin(2 * Math.PI * frequency * i / sampleRate),
                };

                // 淡入处理
                if (i < riseTime)
                {
                    double t = i / (double)riseTime;
                    sample *= Math.Pow(Math.Sin(t * Math.PI / 2), 2);
                }

                // 淡出处理
                if (i >= dotDuration - fallTime)
                {
                    int fallIndex = i - (dotDuration - fallTime);
                    double t = fallIndex / (double)(fallTime - 1);
                    sample *= Math.Pow(Math.Cos(t * Math.PI / 2), 2);
                }

                Dit_buff[i] = (short)(sample * short.MaxValue);
            }
        }

        private void GenerateDahBuffer()
        {
            int dahDuration = 3 * dotDuration;
            Dah_buff = new short[dahDuration];
            for (int i = 0; i < dahDuration; i++)
            {

                double sample =
                config.Waveform switch {
                    "正弦波" =>
                        Math.Sin(2 * Math.PI * frequency * i / sampleRate),
                    "锯齿波" => ((1.0 * frequency * i / sampleRate) - Math.Floor(1.0 * frequency / sampleRate)) - 0.5,
                    "方波" => Math.Ceiling(Math.Sin(2 * Math.PI * frequency * i / sampleRate)) - 0.5,
                    _ => Math.Sin(2 * Math.PI * frequency * i / sampleRate),
                };



                // 淡入处理
                if (i < riseTime)
                {
                    double t = i / (double)riseTime;
                    sample *= Math.Pow(Math.Sin(t * Math.PI / 2), 2);
                }

                // 淡出处理
                if (i >= dahDuration - fallTime)
                {
                    int fallIndex = i - (dahDuration - fallTime);
                    double t = fallIndex / (double)(fallTime - 1);
                    sample *= Math.Pow(Math.Cos(t * Math.PI / 2), 2);
                }

                Dah_buff[i] = (short)(sample * short.MaxValue);
            }
        }


        /// <summary>
        /// 更新频率
        /// </summary>
        /// <param name="frequency"></param>
        public void UpdateFrequency(int frequency)
        {
            this.frequency = frequency;
            UpdateConfig(config);

        }
        /// <summary>
        /// 更新编码
        /// </summary>
        /// <param name="frequency"></param>
        public void UpdateEncoding(Dictionary<char, string> encoding)
        {
            if (encoding != null) {
                this.keys = encoding;
            }        
        }
        /// <summary>        /// 
        /// 更改额外词间隔
        /// </summary>
        /// <param name="extraInterval"></param>
        public void UpdateExtraInterval(decimal extraInterval)
        {

                this.extraInterval = extraInterval;
             
        }
        /// <summary>
        /// 清空播放队列
        /// </summary>
        public void Clean()
        {
            charQueue.Clear();
            audioQueue.Clear();
        }
        /// <summary>
        /// 添加到播放队列
        /// </summary>
        /// <param name="morseCode"></param>
        /// <param name="keys"></param>
        public void AddMorseCode(string morseCode, Dictionary<char, string> keys)
        {
            this.keys = keys;
            AddMorseCode(morseCode, keys, config.Speed);
        }

        /// <summary>
        /// 添加莫尔斯电码到播放队列
        /// </summary>
        /// <param name="morseCode">需要播放的内容</param>
        /// <param name="keys">编码规则</param>
        /// <param name="speed">速度</param>
        /// <param name="vaweMode">波形</param>
        /// <returns>无返回值。</returns>
        public void AddMorseCode(string morseCode, Dictionary<char, string> keys, int speed,string vaweMode) {
            config = MorseConfig.Create(speed,vaweMode);
            UpdateConfig(config);
            this.keys = keys;
            morseCode = morseCode.ToUpperInvariant();

            // 与正文高亮一致：所有空白均为组分隔符，连续空白不生成虚假的播放组。
            string[] chars = morseCode.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            foreach (string c in chars)
            {
                charQueue.Enqueue((c, null));
            }
        }
        public void AddMorseCode(string morseCode, Dictionary<char, string> keys, int speed)
        {
            var waveform = string.IsNullOrWhiteSpace(config.Waveform) ? "正弦波" : config.Waveform;
            AddMorseCode(morseCode, keys, speed, waveform);
        }
        /// <summary>将一轮听抄加入队列，读到首组时才应用该轮速度和波形。</summary>
        /// <param name="message">含报头和报尾的完整报文。</param>
        /// <param name="encoding">本次听抄共用的编码表。</param>
        /// <param name="speed">本轮速度，单位 WPM。</param>
        /// <param name="waveform">本轮波形。</param>
        /// <returns>无返回值。</returns>
        public void QueuePracticePass(string message, Dictionary<char, string> encoding, int speed, string waveform)
        {
            keys = encoding;
            MorseConfig? startConfig = MorseConfig.Create(speed, waveform);
            foreach (string group in message.ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                charQueue.Enqueue((group, startConfig));
                startConfig = null;
            }
        }

        private void ParseMusic()
        {
            parsingGroup = true;
            try { ParseNextGroup(); }
            finally { parsingGroup = false; }
        }

        /// <summary>取出下一组，先应用轮次配置，再生成该组音频。</summary>
        /// <returns>无返回值。</returns>
        private void ParseNextGroup()
        {
            if (charQueue.TryDequeue(out var group))
            {
                if (group.StartConfig != null) UpdateConfig(group.StartConfig);
                string ch = group.Text;
                OnGroupPlay?.Invoke(ch);

                //每个字母
                foreach (char c in ch)
                {
                    //每个莫尔斯
                    if (!keys!.ContainsKey(c))
                    {
                        continue;
                    }
                    var code = keys[c];
                    for (int symbolIndex = 0; symbolIndex < code.Length; symbolIndex++)
                    {
                        char m = code[symbolIndex];
                        switch (m)
                        {
                            case '.': EnqueueTone(Dit_buff!); break;
                            case '-': EnqueueTone(Dah_buff!); break;
                            case ' ': EnqueueSilence(2* dotDuration); break;
                        }
                        // 1T 只位于同一字符的两个符号之间；最后一个符号后的
                        // 静音由下面的字符间隔统一补足，避免多出 1T。
                        if (symbolIndex + 1 < code.Length)
                            EnqueueSilence(dotDuration);
                    }

                    EnqueueSilence(3 * dotDuration); // 字符间隔3T
                }
                EnqueueSilence(4 * dotDuration); // 单词间隔补足到7T
                //处理额外词间隔，这个是一个倍率关系
                if (extraInterval.CompareTo(0) > 0) {
                    EnqueueSilence(Convert.ToInt64(extraInterval * 7 * dotDuration));
                }
            }
        }
        /// <summary>
        /// 静音特定的时长
        /// </summary>
        /// <param name="time"> 时长，毫秒</param>
        public void Mute(Int64 time) {
            //采样率是指1s内有多少个样本
            //现在计算1ms有多少个样本
               EnqueueSilence((sampleRate / 1000) * time);
        }
        /// <summary>
        /// 将音调信号加入队列
        /// </summary>
        private void EnqueueTone(short[] duration)
        {
            foreach (var a in duration)
            {
                audioQueue.Enqueue(a);
            }
        }

        /// <summary>
        /// 将静音信号加入队列
        /// </summary>
        private void EnqueueSilence(long duration)
        {
            for (int i = 0; i < duration; i++)
            {
                audioQueue.Enqueue(0); // 静音
            }
        }

        /// <summary>
        /// 实现 IWaveProvider 的 Read 方法
        /// </summary>
        //public override int Read(short[] buffer, int offset, int count)
        //{
        //    Task? task = null;
        //    if (audioQueue.Count < count * sizeof(short)) {
        //       task= Task.Run(() => ParseMusic());
        //    }

        //    int samplesRead = 0;
        //    while (samplesRead < count) // 每个 float 样本占 4 字节
        //    {
        //        if (audioQueue.Count > 0)
        //        {
        //            audioQueue.TryDequeue(out short sample);
        //            sample = (short)(Volume * sample);
        //            // 直接转换为 short 并限制范围
        //            buffer[offset + samplesRead] = sample;
        //            samplesRead++;
        //        }
        //        else
        //        {
        //            // 如果队列为空，填充静音
        //            buffer[offset + samplesRead] = 0;
        //            samplesRead++;
        //        }
        //    }
        //        task?.Wait();


        //    return samplesRead * sizeof(short);
        //}
        public override int Read(short[] buffer, int offset, int count)
        {
            int samplesRead = 0;
            // 每个 Read 固定一个处理器快照，UI 调整在下次读取生效。
            var currentNoise = System.Threading.Volatile.Read(ref noise);
            while (samplesRead + 1 < count)
            {
                // 当前组的样本读完后才通知下一组，避免预生成音频时提前跳过高亮。
                if (audioQueue.IsEmpty)
                    ParseMusic();

                bool hasSample = audioQueue.TryDequeue(out short sample);
                // 有限流结束时仍返回本次已写入的数据，避免丢掉最后不足一块的音频。
                if (!hasSample && !InfiniteLength)
                    return samplesRead;

                // 仅对实际报文（包括码元、字符和词间静音）加噪，播完后保持安静。
                sample = hasSample && currentNoise != null
                    ? currentNoise.Process(sample, Volume)
                    : (short)(Volume * sample);
                // 每个单声道样本只加噪一次，然后复制到左右声道；count 的单位是 short。
                buffer[offset + samplesRead++] = sample;
                buffer[offset + samplesRead++] = sample;
            }
            return samplesRead;
        }

        /// <summary>
        /// 读取一个已施加音量和噪声的单声道样本。有限长度的报文播完时返回 false。
        /// </summary>
        public bool TryReadMonoSample(out short sample)
        {
            var currentNoise = System.Threading.Volatile.Read(ref noise);
            if (audioQueue.IsEmpty)
                ParseMusic();

            if (!audioQueue.TryDequeue(out short raw))
            {
                sample = 0;
                return InfiniteLength;
            }

            sample = currentNoise != null
                ? currentNoise.Process(raw, Volume)
                : (short)(Volume * raw);
            return true;
        }

    }
}



