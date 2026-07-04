using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using SedentaryBreakTracker.App.Commands;
using SedentaryBreakTracker.App.Models;
using SedentaryBreakTracker.App.Services;

namespace SedentaryBreakTracker.App.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ITimerService _timerService;
    private readonly ISoundService _soundService;
    private readonly IMarkdownReportService _markdownReportService;
    private readonly ISettingsService _settingsService;
    private readonly IAlarmPromptService _alarmPromptService;

    private AppSettings _settings;
    private WorkSession? _session;
    private SessionBlock? _currentBlock;
    private string _currentState = "Sin iniciar";
    private string _phaseTitle = "Configura tu jornada";
    private string _timeRemaining = "00:00";
    private string _cycleProgressText = "Define bloques, minutos de trabajo y minutos de eliptica.";
    private string _motivationMessage = "Move Snack te ayuda a moverte durante tu jornada laboral.";
    private string _notificationTitle = "Bienvenida";
    private string _notificationMessage = "Ajusta tu jornada y luego inicia cuando quieras.";
    private string _completionStatus = "0%";
    private string _workProgressText = "0 / 0 min";
    private string _ellipticalProgressText = "0 / 0 min";
    private string _calorieProgressText = "0 kcal aprox";
    private string _cycleCountText = "0 / 0";
    private string _streakText = "0 ciclos seguidos";
    private string _sessionStartText = "-";
    private string _sessionEndText = "-";
    private string _scheduleSummaryText = string.Empty;
    private string? _lastReportPath;
    private bool _isSessionActive;
    private bool _isPaused;
    private bool _canConfirmWork;
    private bool _canConfirmElliptical;
    private bool _showNotificationCard = true;
    private int _configuredCycles;
    private int _configuredWorkMinutes;
    private int _configuredEllipticalMinutes;
    private readonly Random _random = new();
    private string _bannerImagePath = string.Empty;

    public MainViewModel()
        : this(new TimerService(), new SoundService(), new MarkdownReportService(), new SettingsService(), null)
    {
    }

    public MainViewModel(
        ITimerService timerService,
        ISoundService soundService,
        IMarkdownReportService markdownReportService,
        ISettingsService settingsService,
        IAlarmPromptService? alarmPromptService)
    {
        _timerService = timerService;
        _soundService = soundService;
        _markdownReportService = markdownReportService;
        _settingsService = settingsService;
        _alarmPromptService = alarmPromptService ?? new AlarmPromptService(soundService);
        _settings = _settingsService.LoadSettings();

        _configuredCycles = _settings.Cycles;
        _configuredWorkMinutes = _settings.WorkMinutes;
        _configuredEllipticalMinutes = _settings.EllipticalMinutes;
        _bannerImagePath = GetRandomBannerImagePath();

        Cycles = [];
        BuildCycleRows();

        StartDayCommand = new RelayCommand(StartDay, () => !IsSessionActive);
        FinishDayCommand = new RelayCommand(FinishDay, () => IsSessionActive);
        PauseCommand = new RelayCommand(Pause, () => IsSessionActive && !_isPaused && _currentBlock is not null);
        ResumeCommand = new RelayCommand(Resume, () => IsSessionActive && _isPaused && _currentBlock is not null);
        ConfirmWorkCommand = new RelayCommand(ConfirmWorkCompleted, () => CanConfirmWork);
        ConfirmEllipticalCommand = new RelayCommand(ConfirmEllipticalCompleted, () => CanConfirmElliptical);

        _timerService.Tick += OnTimerTick;
        _timerService.Completed += OnTimerCompleted;

        if (_settingsService.HasCurrentSession())
        {
            TryRestoreSession();
        }
        else
        {
            UpdatePreviewState();
        }

        UpdateProgress();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<CycleRowViewModel> Cycles { get; }
    public ICommand StartDayCommand { get; }
    public ICommand FinishDayCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand ResumeCommand { get; }
    public ICommand ConfirmWorkCommand { get; }
    public ICommand ConfirmEllipticalCommand { get; }

    public string TodayText => DateTime.Now.ToString("dddd, dd MMMM yyyy");

    public int ConfiguredCycles
    {
        get => _configuredCycles;
        set
        {
            var normalized = Normalize(value, 1, 24, 9);
            if (SetProperty(ref _configuredCycles, normalized))
            {
                OnConfigurationChanged();
            }
        }
    }

    public int ConfiguredWorkMinutes
    {
        get => _configuredWorkMinutes;
        set
        {
            var normalized = Normalize(value, 1, 240, 55);
            if (SetProperty(ref _configuredWorkMinutes, normalized))
            {
                OnConfigurationChanged();
            }
        }
    }

    public int ConfiguredEllipticalMinutes
    {
        get => _configuredEllipticalMinutes;
        set
        {
            var normalized = Normalize(value, 1, 120, 5);
            if (SetProperty(ref _configuredEllipticalMinutes, normalized))
            {
                OnConfigurationChanged();
            }
        }
    }

    public string ScheduleSummaryText
    {
        get => _scheduleSummaryText;
        set => SetProperty(ref _scheduleSummaryText, value);
    }

    public string CurrentState
    {
        get => _currentState;
        set => SetProperty(ref _currentState, value);
    }

    public string PhaseTitle
    {
        get => _phaseTitle;
        set => SetProperty(ref _phaseTitle, value);
    }

    public string TimeRemaining
    {
        get => _timeRemaining;
        set => SetProperty(ref _timeRemaining, value);
    }

    public string CycleProgressText
    {
        get => _cycleProgressText;
        set => SetProperty(ref _cycleProgressText, value);
    }

    public string MotivationMessage
    {
        get => _motivationMessage;
        set => SetProperty(ref _motivationMessage, value);
    }

    public string NotificationTitle
    {
        get => _notificationTitle;
        set => SetProperty(ref _notificationTitle, value);
    }

    public string NotificationMessage
    {
        get => _notificationMessage;
        set => SetProperty(ref _notificationMessage, value);
    }

    public bool ShowNotificationCard
    {
        get => _showNotificationCard;
        set => SetProperty(ref _showNotificationCard, value);
    }

    public bool IsSessionActive
    {
        get => _isSessionActive;
        set
        {
            if (SetProperty(ref _isSessionActive, value))
            {
                OnPropertyChanged(nameof(CanEditConfiguration));
                RaiseCommandStateChanged();
            }
        }
    }

    public bool CanEditConfiguration => !IsSessionActive;

    public bool CanConfirmWork
    {
        get => _canConfirmWork;
        set
        {
            if (SetProperty(ref _canConfirmWork, value))
            {
                RaiseCommandStateChanged();
            }
        }
    }

    public bool CanConfirmElliptical
    {
        get => _canConfirmElliptical;
        set
        {
            if (SetProperty(ref _canConfirmElliptical, value))
            {
                RaiseCommandStateChanged();
            }
        }
    }

    public string CompletionStatus
    {
        get => _completionStatus;
        set => SetProperty(ref _completionStatus, value);
    }

    public string WorkProgressText
    {
        get => _workProgressText;
        set => SetProperty(ref _workProgressText, value);
    }

    public string EllipticalProgressText
    {
        get => _ellipticalProgressText;
        set => SetProperty(ref _ellipticalProgressText, value);
    }

    public string CycleCountText
    {
        get => _cycleCountText;
        set => SetProperty(ref _cycleCountText, value);
    }

    public string CalorieProgressText
    {
        get => _calorieProgressText;
        set => SetProperty(ref _calorieProgressText, value);
    }

    public string BannerImagePath
    {
        get => _bannerImagePath;
        set => SetProperty(ref _bannerImagePath, value);
    }

    public string StreakText
    {
        get => _streakText;
        set => SetProperty(ref _streakText, value);
    }

    public string SessionStartText
    {
        get => _sessionStartText;
        set => SetProperty(ref _sessionStartText, value);
    }

    public string SessionEndText
    {
        get => _sessionEndText;
        set => SetProperty(ref _sessionEndText, value);
    }

    public string LastReportPath => _lastReportPath ?? "Aun no generado";

    public bool ExerciseClockSoundEnabled
    {
        get => _settings.ExerciseClockSoundEnabled;
        set
        {
            if (_settings.ExerciseClockSoundEnabled == value)
            {
                return;
            }

            _settings.ExerciseClockSoundEnabled = value;
            _settingsService.SaveSettings(_settings);
            OnPropertyChanged();
            SyncExerciseClockState();
        }
    }

    public void OnWindowClosing()
    {
        _soundService.StopExerciseClock();
        _soundService.StopAlarm();
        if (_session is not null && !_session.IsFinished)
        {
            SaveSessionSnapshot();
        }
    }

    private void StartDay()
    {
        ApplyConfiguredSettings();
        _session = BuildNewSession();
        _lastReportPath = null;
        OnPropertyChanged(nameof(LastReportPath));
        IsSessionActive = true;
        _isPaused = false;
        SessionStartText = FormatTime(_session.StartedAt);
        SessionEndText = "-";
        ShowNotificationCard = true;
        NotificationTitle = "Jornada iniciada";
        NotificationMessage = $"Jornada de {_settings.Cycles} bloques. Trabajo: {_settings.WorkMinutes} min · Eliptica: {_settings.EllipticalMinutes} min.";
        MotivationMessage = "No necesitas perfeccion, necesitas constancia.";
        StartBlock(_session.Blocks[0], TimeSpan.FromMinutes(_settings.WorkMinutes));
        SaveSessionSnapshot();
        UpdateProgress();
    }

    private void FinishDay()
    {
        if (_session is null)
        {
            return;
        }

        if (_alarmPromptService.ShowFinishDayConfirmation())
        {
            FinishSession();
        }
    }

    private void Pause()
    {
        if (_currentBlock is null || _session is null)
        {
            return;
        }

        _timerService.Pause();
        _isPaused = true;
        _session.IsPaused = true;
        _currentBlock.Status = BlockStatus.Paused;
        _soundService.StopExerciseClock();
        CurrentState = "Pausado";
        PhaseTitle = "Respira y vuelve cuando estes listo";
        SaveSessionSnapshot();
        RefreshCycles();
        RaiseCommandStateChanged();
    }

    private void Resume()
    {
        if (_currentBlock is null || _session is null)
        {
            return;
        }

        _timerService.Resume();
        _isPaused = false;
        _session.IsPaused = false;
        _currentBlock.Status = BlockStatus.Active;
        CurrentState = _currentBlock.Type == BlockType.Work ? "Trabajando" : "Eliptica activa";
        PhaseTitle = _currentBlock.Type == BlockType.Work ? "Modo enfoque" : "Hora de mover las piernas";
        SyncExerciseClockState();
        SaveSessionSnapshot();
        RefreshCycles();
        RaiseCommandStateChanged();
    }

    private void ConfirmWorkCompleted()
    {
        if (_currentBlock?.Type != BlockType.Work)
        {
            return;
        }

        ConfirmBlock(_currentBlock);
        CanConfirmWork = false;

        var nextBlock = GetNextBlock();
        if (nextBlock is not null)
        {
            ShowNotificationCard = false;
            StartBlock(nextBlock, TimeSpan.FromMinutes(_settings.EllipticalMinutes));
        }
    }

    private void ConfirmEllipticalCompleted()
    {
        if (_currentBlock?.Type != BlockType.Elliptical)
        {
            return;
        }

        ConfirmBlock(_currentBlock);
        CanConfirmElliptical = false;

        var nextBlock = GetNextBlock();
        if (nextBlock is null)
        {
            FinishSession();
            return;
        }

        ShowNotificationCard = false;
        StartBlock(nextBlock, TimeSpan.FromMinutes(_settings.WorkMinutes));
    }

    private void StartBlock(SessionBlock block, TimeSpan duration)
    {
        _soundService.StopExerciseClock();
        _currentBlock = block;
        if (_session is null)
        {
            return;
        }

        _session.CurrentBlockIndex = _session.Blocks.IndexOf(block);
        _session.RemainingBlockSeconds = (int)duration.TotalSeconds;
        _session.IsPaused = false;

        if (block.StartedAt is null)
        {
            block.StartedAt = DateTime.Now;
        }

        block.Status = BlockStatus.Active;
        block.ConfirmedByUser = false;
        block.ActualDuration = TimeSpan.Zero;
        _isPaused = false;
        CurrentState = block.Type == BlockType.Work ? "Trabajando" : "Eliptica activa";
        PhaseTitle = block.Type == BlockType.Work ? "Trabajo enfocado" : "Pausa activa";
        CycleProgressText = $"Ciclo {block.CycleNumber} de {_settings.Cycles} · {(block.Type == BlockType.Work ? "Trabajo enfocado" : "Eliptica")} · Inicio {FormatTime(block.StartedAt)}";
        TimeRemaining = duration.ToString(@"mm\:ss");
        RefreshCycles();
        RaiseCommandStateChanged();
        SyncExerciseClockState();
        _timerService.Start(duration);
    }

    private void OnTimerTick(object? sender, TimeSpan remaining)
    {
        TimeRemaining = remaining.ToString(@"mm\:ss");

        if (_session is not null)
        {
            _session.RemainingBlockSeconds = (int)remaining.TotalSeconds;
        }
    }

    private void OnTimerCompleted(object? sender, EventArgs e)
    {
        if (_currentBlock is null || _session is null)
        {
            return;
        }

        _currentBlock.FinishedAt ??= DateTime.Now;
        _currentBlock.ActualDuration = _currentBlock.FinishedAt.Value - (_currentBlock.StartedAt ?? _currentBlock.FinishedAt.Value);
        _currentBlock.Status = BlockStatus.AwaitingConfirmation;
        _session.RemainingBlockSeconds = 0;
        _soundService.StopExerciseClock();

        if (_currentBlock.Type == BlockType.Work)
        {
            CurrentState = "Hora de eliptica";
            PhaseTitle = "Bloque de trabajo finalizado";
            NotificationTitle = "Bloque de trabajo finalizado";
            NotificationMessage = $"Trabajo completado de {FormatTime(_currentBlock.StartedAt)} a {FormatTime(_currentBlock.FinishedAt)}. Presiona Iniciar en la alerta para arrancar la eliptica.";
            MotivationMessage = "Tu espalda te lo va a agradecer.";
            CanConfirmWork = false;
            ShowNotificationCard = true;
            SaveSessionSnapshot();
            UpdateProgress();
            RefreshCycles();
            RaiseCommandStateChanged();

            if (_alarmPromptService.ShowWorkFinishedPrompt())
            {
                ConfirmBlock(_currentBlock);
                var nextBlock = GetNextBlock();
                if (nextBlock is not null)
                {
                    ShowNotificationCard = false;
                    StartBlock(nextBlock, TimeSpan.FromMinutes(_settings.EllipticalMinutes));
                }
            }

            return;
        }
        else
        {
            if (_settings.SoundEnabled)
            {
                _soundService.PlayExerciseFinished();
            }

            CurrentState = "Eliptica terminada";
            PhaseTitle = "Bloque de eliptica finalizado";
            NotificationTitle = "Bloque de eliptica finalizado";
            NotificationMessage = $"Eliptica completada de {FormatTime(_currentBlock.StartedAt)} a {FormatTime(_currentBlock.FinishedAt)}. Confirma el cierre en la ventana final.";
            MotivationMessage = "Un ciclo mas cerca de tu meta.";
            CanConfirmElliptical = false;
        }

        ShowNotificationCard = true;
        SaveSessionSnapshot();
        UpdateProgress();
        RefreshCycles();
        RaiseCommandStateChanged();

        if (_currentBlock.Type == BlockType.Elliptical && _alarmPromptService.ShowEllipticalFinishedPrompt())
        {
            ConfirmEllipticalCompleted();
        }
    }

    private void ConfirmBlock(SessionBlock block)
    {
        block.Status = BlockStatus.Completed;
        block.ConfirmedByUser = true;
        block.FinishedAt ??= DateTime.Now;
        block.ActualDuration = block.FinishedAt.Value - (block.StartedAt ?? block.FinishedAt.Value);
        SaveSessionSnapshot();
        UpdateProgress();
        RefreshCycles();
    }

    private SessionBlock? GetNextBlock()
    {
        if (_session is null || _currentBlock is null)
        {
            return null;
        }

        var currentIndex = _session.Blocks.IndexOf(_currentBlock);
        var nextIndex = currentIndex + 1;
        return nextIndex >= _session.Blocks.Count ? null : _session.Blocks[nextIndex];
    }

    private WorkSession BuildNewSession()
    {
        var session = new WorkSession
        {
            Date = DateOnly.FromDateTime(DateTime.Now),
            StartedAt = DateTime.Now,
            TotalCyclesPlanned = _settings.Cycles
        };

        for (var cycle = 1; cycle <= _settings.Cycles; cycle++)
        {
            session.Blocks.Add(new SessionBlock
            {
                CycleNumber = cycle,
                Type = BlockType.Work,
                PlannedDuration = TimeSpan.FromMinutes(_settings.WorkMinutes),
                Status = BlockStatus.Pending
            });
            session.Blocks.Add(new SessionBlock
            {
                CycleNumber = cycle,
                Type = BlockType.Elliptical,
                PlannedDuration = TimeSpan.FromMinutes(_settings.EllipticalMinutes),
                Status = BlockStatus.Pending
            });
        }

        return session;
    }

    private void TryRestoreSession()
    {
        var session = _settingsService.LoadCurrentSession();
        if (session is null || session.IsFinished)
        {
            _settingsService.ClearCurrentSession();
            UpdatePreviewState();
            return;
        }

        _session = session;
        _settings.Cycles = session.TotalCyclesPlanned;
        ConfiguredCycles = session.TotalCyclesPlanned;

        var workBlock = session.Blocks.FirstOrDefault(x => x.Type == BlockType.Work);
        var ellipticalBlock = session.Blocks.FirstOrDefault(x => x.Type == BlockType.Elliptical);
        if (workBlock is not null)
        {
            ConfiguredWorkMinutes = Math.Max(1, (int)Math.Round(workBlock.PlannedDuration.TotalMinutes));
        }

        if (ellipticalBlock is not null)
        {
            ConfiguredEllipticalMinutes = Math.Max(1, (int)Math.Round(ellipticalBlock.PlannedDuration.TotalMinutes));
        }

        IsSessionActive = true;
        _isPaused = session.IsPaused;
        _currentBlock = session.Blocks.ElementAtOrDefault(session.CurrentBlockIndex);
        SessionStartText = FormatTime(session.StartedAt);
        SessionEndText = FormatTime(session.FinishedAt);
        UpdateProgress();
        RefreshCycles();

        if (_currentBlock is null)
        {
            return;
        }

        CurrentState = _currentBlock.Type == BlockType.Work ? "Trabajando" : "Eliptica activa";
        PhaseTitle = session.IsPaused ? "Sesion restaurada en pausa" : "Sesion restaurada";
        CycleProgressText = $"Ciclo {_currentBlock.CycleNumber} de {_settings.Cycles} · {(_currentBlock.Type == BlockType.Work ? "Trabajo enfocado" : "Eliptica")} · Inicio {FormatTime(_currentBlock.StartedAt)}";
        TimeRemaining = TimeSpan.FromSeconds(Math.Max(session.RemainingBlockSeconds, 0)).ToString(@"mm\:ss");
        ShowNotificationCard = true;
        NotificationTitle = "Sesion restaurada";
        NotificationMessage = "Retomamos automaticamente tu progreso anterior.";
        MotivationMessage = "La constancia tambien cuenta cuando se retoma.";

        if (session.IsPaused)
        {
            _currentBlock.Status = BlockStatus.Paused;
            RaiseCommandStateChanged();
            return;
        }

        if (session.RemainingBlockSeconds <= 0 || _currentBlock.Status == BlockStatus.AwaitingConfirmation)
        {
            _currentBlock.Status = BlockStatus.AwaitingConfirmation;
            CurrentState = _currentBlock.Type == BlockType.Work ? "Hora de eliptica" : "Eliptica terminada";
            PhaseTitle = _currentBlock.Type == BlockType.Work ? "Bloque de trabajo finalizado" : "Eliptica finalizada";
            NotificationTitle = _currentBlock.Type == BlockType.Work ? "Bloque pendiente de confirmar" : "Pausa pendiente de confirmar";
            NotificationMessage = _currentBlock.Type == BlockType.Work
                ? "Retomaste la app con un bloque de trabajo ya vencido. Presiona Trabajo completado para seguir."
                : "Retomaste la app con una pausa ya vencida. Se abrira la ventana final para confirmar el cierre.";
            CanConfirmWork = _currentBlock.Type == BlockType.Work;
            CanConfirmElliptical = false;
            ShowNotificationCard = true;
            RaiseCommandStateChanged();

            if (_currentBlock.Type == BlockType.Elliptical && _alarmPromptService.ShowEllipticalFinishedPrompt())
            {
                ConfirmEllipticalCompleted();
            }

            return;
        }

        _currentBlock.Status = BlockStatus.Active;
        SyncExerciseClockState();
        _timerService.Start(TimeSpan.FromSeconds(Math.Max(session.RemainingBlockSeconds, 0)));
    }

    private void FinishSession()
    {
        if (_session is null)
        {
            return;
        }

        _timerService.Stop();
        _soundService.StopExerciseClock();
        _soundService.StopAlarm();
        _session.FinishedAt = DateTime.Now;
        _session.IsFinished = true;
        CurrentState = "Finalizado";
        PhaseTitle = "Jornada completada";
        IsSessionActive = false;
        _isPaused = false;
        CanConfirmWork = false;
        CanConfirmElliptical = false;
        ShowNotificationCard = true;
        NotificationTitle = "Jornada finalizada";
        SessionEndText = FormatTime(_session.FinishedAt);

        _lastReportPath = _markdownReportService.GenerateDailyReport(_session, _settings);
        OnPropertyChanged(nameof(LastReportPath));
        _settingsService.ClearCurrentSession();
        UpdateProgress();
        RefreshCycles();

        NotificationMessage = $"Registro guardado en: {_lastReportPath}";
        MotivationMessage = "Cada pausa activa cuenta para reducir el sedentarismo.";

        _alarmPromptService.ShowSessionCompletedMessage(SessionStartText, SessionEndText, _lastReportPath);

        RaiseCommandStateChanged();
    }

    private void UpdateProgress()
    {
        var plannedWork = ConfiguredWorkMinutes * ConfiguredCycles;
        var plannedElliptical = ConfiguredEllipticalMinutes * ConfiguredCycles;

        if (_session is null)
        {
            CompletionStatus = "0%";
            WorkProgressText = $"0 / {plannedWork} min";
            EllipticalProgressText = $"0 / {plannedElliptical} min";
            CalorieProgressText = "0 kcal aprox";
            CycleCountText = $"0 / {ConfiguredCycles}";
            StreakText = "0 ciclos seguidos";
            return;
        }

        var summary = _markdownReportService.BuildSummary(_session, _settings);
        CompletionStatus = $"{summary.CompliancePercentage:F0}%";
        WorkProgressText = $"{summary.CompletedWorkMinutes} / {summary.PlannedWorkMinutes} min";
        EllipticalProgressText = $"{summary.CompletedEllipticalMinutes} / {summary.PlannedEllipticalMinutes} min";
        CalorieProgressText = $"{summary.EstimatedCaloriesBurned} kcal aprox";
        CycleCountText = $"{summary.CompletedCycles} / {_settings.Cycles}";
        StreakText = $"{summary.CompletedCycles} ciclos seguidos";
    }

    private void RefreshCycles()
    {
        for (var cycle = 1; cycle <= ConfiguredCycles; cycle++)
        {
            var row = Cycles.First(x => x.CycleNumber == cycle);
            var work = _session?.Blocks.FirstOrDefault(x => x.CycleNumber == cycle && x.Type == BlockType.Work);
            var elliptical = _session?.Blocks.FirstOrDefault(x => x.CycleNumber == cycle && x.Type == BlockType.Elliptical);
            row.Update(work, elliptical, ConfiguredWorkMinutes, ConfiguredEllipticalMinutes);
        }
    }

    private void SaveSessionSnapshot()
    {
        if (_session is null)
        {
            return;
        }

        _settingsService.SaveCurrentSession(_session);
    }

    private void ApplyConfiguredSettings()
    {
        _settings.Cycles = ConfiguredCycles;
        _settings.WorkMinutes = ConfiguredWorkMinutes;
        _settings.EllipticalMinutes = ConfiguredEllipticalMinutes;
        _settingsService.SaveSettings(_settings);
    }

    private void SyncExerciseClockState()
    {
        if (_currentBlock?.Type == BlockType.Elliptical &&
            IsSessionActive &&
            !_isPaused &&
            _settings.ExerciseClockSoundEnabled)
        {
            _soundService.StartExerciseClockLoop();
            return;
        }

        _soundService.StopExerciseClock();
    }

    private void OnConfigurationChanged()
    {
        BuildCycleRows();
        UpdateProgress();
        UpdatePreviewState();
    }

    private void BuildCycleRows()
    {
        var previous = Cycles.ToDictionary(x => x.CycleNumber);
        Cycles.Clear();

        for (var i = 1; i <= ConfiguredCycles; i++)
        {
            if (!previous.TryGetValue(i, out var row))
            {
                row = new CycleRowViewModel { CycleNumber = i };
            }

            row.Update(null, null, ConfiguredWorkMinutes, ConfiguredEllipticalMinutes);
            Cycles.Add(row);
        }
    }

    private void UpdatePreviewState()
    {
        if (IsSessionActive)
        {
            return;
        }

        PhaseTitle = "Configura tu jornada";
        CurrentState = "Sin iniciar";
        TimeRemaining = $"{ConfiguredWorkMinutes:D2}:00";
        CycleProgressText = $"Al iniciar vas a crear {ConfiguredCycles} bloques de trabajo y {ConfiguredCycles} bloques de eliptica.";
        ScheduleSummaryText = $"{ConfiguredCycles} bloques de trabajo + {ConfiguredCycles} bloques de eliptica";
        NotificationTitle = "Jornada lista para crear";
        NotificationMessage = $"Trabajo: {ConfiguredWorkMinutes} min · Eliptica: {ConfiguredEllipticalMinutes} min. Al presionar iniciar se arma toda la jornada.";
        SessionStartText = "-";
        SessionEndText = "-";
        ShowNotificationCard = true;
        RefreshCycles();
    }

    private void RaiseCommandStateChanged()
    {
        foreach (var command in new ICommand[]
                 {
                     StartDayCommand,
                     FinishDayCommand,
                     PauseCommand,
                     ResumeCommand,
                     ConfirmWorkCommand,
                     ConfirmEllipticalCommand
                 })
        {
            if (command is RelayCommand relayCommand)
            {
                relayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private static int Normalize(int value, int min, int max, int fallback)
    {
        if (value <= 0)
        {
            return fallback;
        }

        return Math.Max(min, Math.Min(max, value));
    }

    private static string FormatTime(DateTime? value) => value?.ToString("HH:mm") ?? "-";

    private string GetRandomBannerImagePath()
    {
        var multiFolder = Path.Combine(AppContext.BaseDirectory, "multi");
        if (!Directory.Exists(multiFolder))
        {
            return string.Empty;
        }

        var files = Directory.GetFiles(multiFolder, "fondo*.png");
        if (files.Length == 0)
        {
            return string.Empty;
        }

        return files[_random.Next(files.Length)];
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
