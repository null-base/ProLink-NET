﻿using ProLink_NET.Core;
using ProLink_NET.Models;

Console.WriteLine("=== ProLink-NET: Pioneer Pro DJ Link Bridge ===");
Console.WriteLine("    (beat-link C# port)");
Console.WriteLine();

using var cts = new CancellationTokenSource();

// LifecycleManager で全サービスを統合管理
await using var manager = new LifecycleManager("ProLink-NET");

// === イベントハンドラの設定 ===

// ライフサイクル状態
manager.StateChanged += (_, state) =>
{
    Console.WriteLine($"[Lifecycle] 状態: {state}");
};

// デバイス発見イベント
manager.DeviceFinder.DeviceFound += (_, device) =>
{
    Console.WriteLine($"[DeviceFinder] [+] デバイス発見: {device}");
};

manager.DeviceFinder.DeviceLost += (_, device) =>
{
    Console.WriteLine($"[DeviceFinder] [-] デバイス消失: {device.DeviceName} #{device.DeviceNumber}");
};

// ビートイベント
manager.BeatFinder.BeatReceived += (_, beat) =>
{
    var role = beat.IsMaster ? "[MASTER]" : "        ";
    Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {role} Player {beat.DeviceNumber} | " +
                      $"BPM: {beat.EffectiveTempo:F2} | Beat: {beat.BeatWithinBar}/4");
};

// CDJ ステータスイベント
manager.VirtualCdj.CdjStatusReceived += (_, status) =>
{
    string state = status.PlayState switch
    {
        PlayState.Playing => "> PLAY ",
        PlayState.Looping => "@ LOOP ",
        PlayState.Cued => "| CUE  ",
        PlayState.CuePlaying => "> CUE> ",
        PlayState.Paused => "| PAUSE",
        PlayState.Stopped => "# STOP ",
        PlayState.Searching => ">> SEEK",
        PlayState.Ended => "# END  ",
        _ => status.IsPlaying ? "> PLAY " : "# STOP "
    };
    string master = status.IsTempoMaster ? " [M]" : "    ";
    string sync = status.IsSynced ? " [S]" : "    ";
    string onAir = status.IsOnAir ? " ON-AIR" : "       ";
    Console.WriteLine($"[CDJ #{status.DeviceNumber}] {state}{master}{sync}{onAir} " +
                      $"BPM:{status.EffectiveTempo:F2} Track:{status.TrackNumber} Beat:{status.BeatWithinBar}/4");
};

// ミキサーステータスイベント
manager.VirtualCdj.MixerStatusReceived += (_, status) =>
{
    string master = status.IsTempoMaster ? " [MASTER]" : "";
    Console.WriteLine($"[Mixer #{status.DeviceNumber}]{master} BPM:{status.EffectiveTempo:F2}");
};

// マスター変更イベント
manager.MasterFinder.MasterChanged += (_, update) =>
{
    if (update != null)
        Console.WriteLine($"[MasterFinder] >> 新しいマスター: {update.DeviceName} #{update.DeviceNumber}");
    else
        Console.WriteLine($"[MasterFinder] マスター不明");
};

manager.MasterFinder.MasterTempoChanged += (_, tempo) =>
{
    Console.WriteLine($"[MasterFinder] ~ マスターテンポ: {tempo:F2} BPM");
};

// On-Air 状態変更イベント
manager.OnAirFinder.OnAirChanged += (_, e) =>
{
    string icon = e.IsOnAir ? "ON-AIR" : "OFF-AIR";
    Console.WriteLine($"[OnAirFinder] Player #{e.DeviceNumber}: {icon}");
};

// トラック位置更新イベント (高頻度のため、再生中のみ表示)
manager.TimeFinder.PositionUpdated += (_, info) =>
{
    // 高頻度なので一部だけ表示 (ビート1の時だけ)
    if (info is { IsPlaying: true, BeatWithinBar: 1 })
    {
        var time = TimeSpan.FromSeconds(info.EstimatedTimeSeconds);
        Console.WriteLine($"[TimeFinder] Player #{info.DeviceNumber} " +
                          $"Track:{info.TrackNumber} Time:{time:mm\\:ss} Beat:{info.BeatNumber}");
    }
};

// === 起動 ===
try
{
    Console.WriteLine("[System] Starting Pro DJ Link Bridge...");
    await manager.StartAsync(deviceDiscoveryWait: TimeSpan.FromSeconds(1), ct: cts.Token);

    Console.WriteLine($"[System] VirtualCdj: Device #{manager.VirtualCdj.DeviceNumber} " +
                      $"(IP: {manager.VirtualCdj.LocalAddress}, " +
                      $"MAC: {ProLink_NET.Util.PacketUtil.FormatMacAddress(manager.VirtualCdj.MacAddress)})");

    Console.WriteLine();
    Console.WriteLine("[Success] Pro DJ Link Bridge is running.");
    Console.WriteLine($"[Info] 発見済みデバイス数: {manager.DeviceFinder.CurrentDevices.Count}");
    Console.WriteLine("--------------------------------------------------");
    Console.WriteLine("Press any key to stop the bridge...");
    Console.WriteLine();

    // キー入力があるまで待機
    await Task.Run(() => Console.ReadKey(intercept: true), cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("\n[System] Shutting down...");
}
catch (Exception ex)
{
    Console.WriteLine($"\n[Error] Critical Failure: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
}
finally
{
    Console.WriteLine("[System] Stopping services...");
    await manager.StopAsync();
    Console.WriteLine("[System] Pro DJ Link Bridge stopped.");
}

