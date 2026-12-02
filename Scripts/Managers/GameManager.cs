using System;
using Godot;
using VoidPath.Resources;

namespace VoidPath.Managers;

public enum RunState
{
    Playing = 0,
    BossFight = 1,
    Victory = 2,
    Defeat = 3
}

/// <summary>
/// Менеджер забега: таймер (15 мин), переходы в бой с боссом, победа и поражение.
/// </summary>
public partial class GameManager : Node
{
    [Export] public RunConfigData? RunConfig { get; set; }

    public event Action<RunState>? StateChanged;
    public event Action? BossPhaseStarted;
    public event Action<bool>? RunEnded;

    public RunState State { get; private set; } = RunState.Playing;
    public float ElapsedTime { get; private set; }
    public float RunDuration => RunConfig?.RunDurationSeconds ?? 900f;
    public ulong RunSeed { get; private set; } = 20261202UL;
    public bool IsBossSpawned { get; private set; }

    public void StartRun(ulong seed)
    {
        RunSeed = seed;
        ElapsedTime = 0f;
        IsBossSpawned = false;
        SetState(RunState.Playing);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (State != RunState.Playing)
        {
            return;
        }

        ElapsedTime += (float)delta;
        if (ElapsedTime >= RunDuration && !IsBossSpawned)
        {
            ElapsedTime = RunDuration;
            IsBossSpawned = true;
            SetState(RunState.BossFight);
            BossPhaseStarted?.Invoke();
        }
    }

    public void NotifyPlayerDied()
    {
        if (State == RunState.Victory || State == RunState.Defeat)
        {
            return;
        }

        SetState(RunState.Defeat);
        RunEnded?.Invoke(false);
    }

    public void NotifyBossDefeated()
    {
        if (State == RunState.Victory || State == RunState.Defeat)
        {
            return;
        }

        SetState(RunState.Victory);
        RunEnded?.Invoke(true);
    }

    private void SetState(RunState next)
    {
        if (State == next)
        {
            return;
        }

        State = next;
        StateChanged?.Invoke(State);
    }
}

