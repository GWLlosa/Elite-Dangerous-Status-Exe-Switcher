using System;

namespace StateWatcher;

public sealed record StateConfig(
    string Name,
    bool Enabled = true
);

public sealed record WatcherConfig(
    string? StatusPath,
    StateConfig[]? States
);
