---
name: verify-in-editor
description: Compile, play and check this s&box project through the running editor via sbox-cli: wait for hotload, check compile errors, enter play mode, read the console, screenshot, optionally add a second network client. Use after any C# or scene change, or when asked to "test", "verify" or "check it works".
---

# Verify in editor

## 0. Locate sbox-cli
`<engine>/bin/managed/sbox-cli.exe`. `<engine>` is the `FACEPUNCH_ENGINE` user env var
(`[Environment]::GetEnvironmentVariable('FACEPUNCH_ENGINE','User')`), otherwise
`C:\Program Files (x86)\Steam\steamapps\common\sbox`. Run it **from the repo root**. For anything not covered here:
`sbox-cli --skill sbox-cli`.

If `sbox-cli --list` shows no editor for this project, ask the user to open it. Don't launch your own unless asked.

Call `--call` from **bash**; PowerShell breaks the JSON argument. Paths for `run_csharp {"path":...}` must be
Windows-style (`cygpath -m`).

## 1. Compile
Quickest: `pwsh ./scripts/compile-check.ps1 -WarningsAsErrors`. Exit 0 = clean. It attaches to the open editor, or
opens one and closes it afterwards.

Manual:
1. `sbox-cli --call editor_status`. Repeat until `IsCompiling` is false.
2. If `LastCompileSucceeded` is false, `sbox-cli --call compile_status`, fix every error, go back to 1. Fix warnings
   in files you touched.

The console keeps **old** compile errors. Read it with `since: <cursor>` taken before your change.

## 2. Play
```
sbox-cli --call call_tools '{"calls":[{"name":"read_console","arguments":{"limit":1}},{"name":"play_start"}]}'
```
Note the console `Cursor: N`. After a few seconds:
```
sbox-cli --call read_console '{"minimumLevel":"Warn","since":N,"limit":100}'
```
Any exception from our code is a failure.

## 3. Look (visual changes)
- Play mode: `camera_screenshot`. Editor: `set_editor_camera` then `editor_camera_screenshot`. UI: `ui_screenshot`.
- Open the image and actually look at it. Describe what you see.

## 4. Network (anything networked)
- `network_status` → `network_start_hosting` → `network_spawn_instance` to add a local client. Give it ~20 s to join.
- Check the behaviour from the client's side too. For TTT, also check **what the client knows**: with `run_csharp`
  on the client, confirm secrets (other players' roles, credits, C4) aren't present unless they should be.
- `network_spawn_instance` returns a `ProcessId` that keeps running after `play_stop`. Kill it when done
  (`taskkill //PID <id> //F`).

## 5. Clean up and report
- `play_stop`. Only `save_scene` if you changed the scene on purpose.
- Report: compile result, console errors/warnings (quoted), what screenshots showed, and what you could not verify.
- Never claim it works without having seen it.

Confirm tool names and arguments with `search_tools`; the registry changes with hotloads.
