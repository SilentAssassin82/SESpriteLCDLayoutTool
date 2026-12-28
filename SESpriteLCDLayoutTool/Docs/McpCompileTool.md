# MCP Script Tools: Compile and Run

The MCP server exposes `compile_pb_script` and `run_pb_script` for standalone C#
scripts, plus `pipeline_compile` and `pipeline_run` for source embedded in a
layout. The companion LCD tool provides the SE-aware Roslyn pipeline and a
headless runtime harness; neither operation opens the GUI or runs a full game.

---

## How the headless modes work

```
SESpriteLCDLayoutTool.exe --compile <absolute-path-to-script.cs>
SESpriteLCDLayoutTool.exe --run <absolute-path-to-script.cs>
SESpriteLCDLayoutTool.exe --run <absolute-path-to-script.cs> <simulatedUpdateTicks>
```

- Both modes write **one JSON line** to stdout, then exit (no window is shown).
- Success/failure is communicated via the JSON payload. `--compile` only
  compiles; `--run` compiles and executes in the headless harness.
- `--run` without a tick count preserves its original one-shot behavior. Passing
  `simulatedUpdateTicks` opts into deterministic PB scheduling over that many
  simulated Update1 ticks (1..10,000). `Main` runs only on ticks selected by
  `Runtime.UpdateFrequency`; frame results include tick, update source, sprites,
  Echo output, timings, and any runtime error.
- Update1, Update10, Update100, and Once flags are supported, including combined
  periodic flags. Once is consumed before its invocation so the script can
  re-arm it from `Main`. Each simulated tick is 1/60 second; PB scripts only.
- The tool uses the same SE type stubs, boilerplate wrapping, and line-number
  adjustment that the GUI uses — compiler errors reference your original lines.

### Output schema

```jsonc
// success
{ "success": true,  "errors": null,               "scriptType": "ProgrammableBlock" }

// failure
{ "success": false, "errors": "(3,1): error CS0246: The type 'IMyTextSurface' could not be found…\n(7,5): error CS0103: …", "scriptType": "ProgrammableBlock" }
```

| Field        | Type            | Notes |
|--------------|-----------------|-------|
| `success`    | bool            | `true` = compiled clean |
| `errors`     | string \| null  | Line-adjusted `(line,col): error/warning CSxxxx: …` text; `null` on success |
| `scriptType` | string \| null  | `"ProgrammableBlock"`, `"LcdHelper"`, `"ModSurface"`, `"PulsarPlugin"`, `"TorchPlugin"` |

Errors are `\n`-separated within the string.  Each entry follows the standard
csc format so they can be parsed with a simple regex:

```
\((\d+),(\d+)\):\s*(error|warning)\s+(CS\d+):\s*(.+)
```

---

## Calling the MCP tools

These tools are already registered by the MCP server; clients call them by name
and pass the complete C# source in the `script` argument. For example:

```json
{
  "name": "run_pb_script",
  "arguments": {
    "script": "public class Program { public void Main() { } }"
  }
}
```

For compilation, use `compile_pb_script` with the same argument shape. The
server writes the source to a temporary `.cs` file and invokes the companion
application's `--compile` or `--run` mode. Compilation has a 30-second timeout;
execution has a 60-second timeout. The temporary source file is removed after
the operation.

### Run result

`run_pb_script` compiles and executes the script in the headless harness. Its
JSON response has this shape (fields may be null or empty when not applicable):

```json
{
  "success": true,
  "error": null,
  "scriptType": "ProgrammableBlock",
  "spriteCount": 3,
  "echoLog": [],
  "methodTimings": {},
  "simulatedTicks": 10,
  "executedUpdateCount": 10,
  "frames": [
    {
      "tick": 1,
      "updateType": 16,
      "error": null,
      "sprites": [],
      "echoLog": [],
      "methodTimings": {}
    }
  ],
  "diagnostics": []
}
```

| Field | Meaning |
|---|---|
| `success` | Whether the compile-and-run operation succeeded |
| `error` | Runtime or operation error, or `null` when there is no top-level error |
| `scriptType` | Detected script type, when available |
| `spriteCount` | Total sprites drawn across the dispatched calls (multi-update mode); one-shot count otherwise |
| `echoLog` | Messages captured from script `Echo` calls across dispatched calls |
| `methodTimings` | Sum of per-method timings across dispatched frames |
| `simulatedTicks` | Number of simulated Update1 ticks requested (multi-update mode) |
| `executedUpdateCount` | Number of scheduled `Main` calls actually executed |
| `frames` | Per-call tick, numeric `UpdateType` flags, sprite geometry/color, Echo, timings, and error |
| `diagnostics` | Structured compiler diagnostics |

A successful call with `spriteCount > 0` indicates that the script drew in the
harness. In multi-update mode, `spriteCount` totals sprites captured across all
scheduled calls, and `frames` lets clients compare sprite positions over time.
A zero sprite count is not necessarily a failure for scripts that do not draw
sprites or whose update frequency did not fire during the requested ticks. The
headless harness does not provide real game state or IGC traffic, so a runtime
failure can reflect missing game inputs rather than a compile error. Use
`compile_pb_script` first when you need to isolate compiler problems.

---

## Recommended LLM workflow

For any layout, rig, or animation task, first call the MCP tool `get_lcd_workflow_guide`. It returns the server-embedded decision tree and clearly states which operations the MCP does not expose. Each relevant tool description also includes its immediate prerequisites, because clients may not automatically load Markdown documentation into the model context.

### Standalone PB / LCD script

1. Draft the full C# source.
2. Call `compile_pb_script` with `script=<source>`.
3. If `success` is false, prefer `diagnostics[]` for the line, column, code,
   severity, and message. Fix the source and compile again.
4. After a successful compile, call `run_pb_script` with the full source to
   check headless runtime behavior. Review `success`, `spriteCount`, `echoLog`,
   `methodTimings`, and any diagnostics/errors.
5. Report the final source and explain that headless execution is not a
   substitute for testing in the game.

### Source embedded in a `.seld` layout

Use `pipeline_compile(layoutPath, outputPath)` to inject layout-driven code and
compile the resulting source. Use `pipeline_run(layoutPath, outputPath)` to
inject, compile, and execute it in one call. These two tools require embedded
source in the layout; use `layout_info` to check `hasOriginalSource` first. The
output path is retained for inspection. Pipeline responses include separate
`inject`, `compile`, and (for `pipeline_run`) `run` results.

Always check each stage's `success` value. Compile success is a hard check;
headless run results are a soft signal because the harness has no real game
traffic.

---

## Notes and requirements

- The memory-only tools do not require the companion application. Compile, run,
  API-stub, layout, rig, animation, and pipeline tools require
  `SESpriteLCDLayoutTool.exe` beside `mcp_binary_server.exe`.
- The MCP server returns the companion tool's JSON response as text. Compile/run
  responses use `errors` and `diagnostics`; layout/rig responses generally use
  `error`. Check `success` first. When the companion version is available, the
  MCP wrapper adds `toolVersion` and `stubHash` to JSON responses.
- The companion application uses SE API stubs and script-type-specific wrapping.
  A type missing from the stubs can produce a compiler error even if it exists
  in the live game API. `get_se_api_stubs` returns the current stub source.
- `run_pb_script` and `pipeline_run` execute code in a headless harness. They
  should only be used with scripts the user intends to test; they do not prove
  live-game behavior or cover real game state, players, or IGC traffic.
