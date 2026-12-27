using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using BrainWaves.Audio;
using BrainWaves.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BrainWaves.Services
{
    /// <summary>
    /// 좌우 주파수, 채널 음량, 전체 음량과 재생 여부를 앱 전체에 하나만 두고 소리에 반영한다.
    /// 화면은 이 인스턴스에 바인딩한다. 값을 바꾸면 재생 중인 소리에 바로 적용되고, 멈춰 있으면 다음 재생에 쓰인다.
    /// 전체 음량은 설정 파일에 저장해 다음 실행에도 이어 쓴다.
    /// </summary>
    // INTENT: 페이지와 그 ViewModel은 탭을 옮길 때마다 새로 만들어진다. 소리 값을 페이지마다 두고 메시지로 맞추면
    // 재생하지 않는 동안 바꾼 값이 페이지와 함께 사라지고, 사본마다 값이 달라 어느 값으로 재생할지가 경우에 따라 바뀐다.
    // 그래서 값의 원본을 여기 하나로 두고 화면은 읽고 쓰기만 한다. 업데이트 상태를 UpdatesViewModel 하나에 두는 것과 같은 원칙이다.
    // UI 스레드에서만 쓴다. 소리를 만드는 스레드에 값을 넘기고 그 값을 끊기지 않게 소리에 반영하는 일은 Audio 폴더의 모듈이 맡는다.
    public sealed class AudioService : ObservableObject
    {
        /// <summary>채널 주파수의 하한(Hz). 슬라이더와 0.01 Hz 버튼이 같은 범위를 쓴다.</summary>
        public const double MinFrequency = 20;

        /// <summary>채널 주파수의 상한(Hz).</summary>
        public const double MaxFrequency = 500;

        /// <summary>채널 음량과 전체 음량의 최댓값. 음량은 0에서 이 값 사이의 백분율이다.</summary>
        public const double MaxLevel = 100;

        // 슬라이더를 끄는 동안에는 값이 잇달아 바뀌므로, 움직임이 멈춘 뒤에 한 번만 저장한다.
        private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

        public static AudioService Instance { get; } = new();

        private readonly BinauralPlayer _sound = new();
        private readonly SettingsStore _settings = SettingsStore.Instance;
        private readonly DispatcherTimer _saveTimer;

        private double _leftFrequency = 75;
        private double _rightFrequency = 73;
        private double _leftGain = 50;
        private double _rightGain = 50;
        private double _masterVolume;
        private bool _isPlaying;

        private AudioService()
        {
            _sound.Stopped += () => IsPlaying = false;
            _masterVolume = ClampLevel(_settings.Current.MasterVolume);
            _saveTimer = new DispatcherTimer { Interval = SaveDelay };
            _saveTimer.Tick += (_, _) => SaveMasterVolume();

            _sound.SetFrequencies(_leftFrequency, _rightFrequency);
            ApplyLevels();
        }

        public double LeftFrequency
        {
            get => _leftFrequency;
            set
            {
                if (SetProperty(ref _leftFrequency, ClampFrequency(value))) OnFrequencyChanged();
            }
        }

        public double RightFrequency
        {
            get => _rightFrequency;
            set
            {
                if (SetProperty(ref _rightFrequency, ClampFrequency(value))) OnFrequencyChanged();
            }
        }

        /// <summary>왼쪽 채널 음량(백분율).</summary>
        public double LeftGain
        {
            get => _leftGain;
            set
            {
                if (SetProperty(ref _leftGain, ClampLevel(value))) ApplyLevels();
            }
        }

        /// <summary>오른쪽 채널 음량(백분율).</summary>
        public double RightGain
        {
            get => _rightGain;
            set
            {
                if (SetProperty(ref _rightGain, ClampLevel(value))) ApplyLevels();
            }
        }

        /// <summary>두 채널에 함께 곱하는 전체 음량(백분율).</summary>
        public double MasterVolume
        {
            get => _masterVolume;
            set
            {
                if (!SetProperty(ref _masterVolume, ClampLevel(value))) return;

                ApplyLevels();
                _saveTimer.Stop();
                _saveTimer.Start();
            }
        }

        /// <summary>두 채널의 주파수 차이. 들리는 바이노럴 비트의 주파수다.</summary>
        public double Beat => Math.Abs(_leftFrequency - _rightFrequency);

        public BrainwaveBand Band => BrainwaveBand.FromBeat(Beat);

        public bool IsPlaying
        {
            get => _isPlaying;
            private set => SetProperty(ref _isPlaying, value);
        }

        internal event Action? PlaybackFailed;

        public void Play()
        {
            if (!IsPlaying) StartPlayback();
        }

        internal void SwitchOutput()
        {
            if (IsPlaying) StartPlayback();
        }

        private void StartPlayback()
        {
            try
            {
                _sound.Play(_settings.Current.OutputDeviceId);
                IsPlaying = true;
            }
            catch (Exception ex)
            {
                // 출력 장치가 없거나 쓸 수 없으면 재생하지 않은 상태로 남긴다. 열다 만 장치는 BinauralPlayer가 닫는다.
                IsPlaying = false;
                Debug.WriteLine($"[AudioService] Failed to start playback: {ex.Message}");
                PlaybackFailed?.Invoke();
            }
        }

        /// <summary>
        /// 두 채널의 주파수를 바꾸고 재생한다. 프리셋을 고를 때 쓰며, 채널 음량과 전체 음량은 그대로 둔다.
        /// 이미 재생 중이면 소리를 끊지 않고 주파수만 옮긴다.
        /// </summary>
        public void Play(double leftFrequency, double rightFrequency)
        {
            LeftFrequency = leftFrequency;
            RightFrequency = rightFrequency;
            Play();
        }

        /// <summary>
        /// 소리를 줄여 멈춘다. 화면은 바로 멈춘 상태가 되고, 소리는 짧게 줄어든 뒤 사라진다.
        /// </summary>
        public void Stop()
        {
            _sound.Stop();
            IsPlaying = false;
        }

        /// <summary>
        /// 앱을 끝낼 때 부른다. 소리가 다 줄어들 때까지 잠깐 기다려 출력 장치를 놓고, 아직 저장하지 않은 전체 음량을 저장한다.
        /// </summary>
        public void Shutdown()
        {
            _sound.Dispose();
            IsPlaying = false;
            if (_saveTimer.IsEnabled) SaveMasterVolume();
        }

        private void OnFrequencyChanged()
        {
            _sound.SetFrequencies(_leftFrequency, _rightFrequency);
            OnPropertyChanged(nameof(Beat));
            OnPropertyChanged(nameof(Band));
        }

        private void ApplyLevels()
        {
            _sound.SetGains(_leftGain / MaxLevel, _rightGain / MaxLevel);
            _sound.SetMasterVolume(_masterVolume / MaxLevel);
        }

        private void SaveMasterVolume()
        {
            _saveTimer.Stop();
            var volume = _masterVolume;

            try
            {
                _settings.Update(settings => settings with { MasterVolume = volume });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 저장하지 못해도 이번 실행 동안은 바꾼 음량으로 계속 재생한다.
                Debug.WriteLine($"[AudioService] Failed to save master volume: {ex.Message}");
            }
        }

        private static double ClampFrequency(double value) => Math.Clamp(value, MinFrequency, MaxFrequency);

        private static double ClampLevel(double value) => Math.Clamp(value, 0, MaxLevel);
    }
}
