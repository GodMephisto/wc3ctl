// tests/Wc3.Tests/CliMcpParityTests.cs
// Guards that wc3ctl's two surfaces stay in lockstep, everything an agent can do
// through the MCP server, a human can do through the CLI, and no CLI verb appears
// without a conscious parity decision. Both surfaces are thin wrappers over
// Wc3.Commands, so this catches "wired one side, forgot the other" drift, the exact
// failure mode that let terrain/place_unit/object_set land on MCP before the CLI.
using System.CommandLine;
using System.Reflection;
using ModelContextProtocol.Server;
using Wc3.Mcp;

namespace Wc3.Tests;

public class CliMcpParityTests
{
    // Every MCP tool -> the CLI command path that performs the same operation.
    private static readonly Dictionary<string, string> ToolToCliPath = new(StringComparer.Ordinal)
    {
        ["audit_map"] = "audit",
        ["audit_trend"] = "audit trend",
        ["deprotect_map"] = "deprotect",
        ["file_list"] = "file list",
        ["file_get_text"] = "file get-text",
        ["file_set"] = "file set",
        ["map_info"] = "info",
        ["map_overview"] = "overview",
        ["map_optimize"] = "map optimize",
        ["mcp_audit_annotations"] = "mcp audit-annotations",
        ["list_files"] = "ls",
        ["object_form"] = "object form",
        ["unit_abilities"] = "unit abilities",
        ["object_field_options"] = "object options",
        ["asset_list"] = "asset list",
        ["asset_unused"] = "asset unused",
        ["asset_report"] = "asset report",
        ["asset_duplicates"] = "asset duplicates",
        ["asset_audit"] = "asset audit",
        ["asset_size_report"] = "asset size-report",
        ["asset_replace"] = "asset replace",
        ["asset_model_lint"] = "asset model-lint",
        ["asset_thumbnails"] = "asset thumbnails",
        ["asset_convert_batch"] = "asset convert-batch",
        ["asset_import_wire"] = "asset import-wire",
        ["model_export_obj"] = "model export-obj",
        ["model_import"] = "model import",
        ["model_audit"] = "model audit",
        ["model_optimize"] = "model optimize",
        ["model_lint"] = "model lint",
        ["model_primitive"] = "model primitive",
        ["model_compare"] = "model compare",
        ["model_squish"] = "model squish",
        ["model_lod"] = "model lod",
        ["texture_optimize"] = "texture optimize",
        ["texture_atlas"] = "texture atlas",
        ["lint"] = "lint",
        ["lint_baseline"] = "lint baseline",
        ["validate"] = "validate",
        ["validate_strict"] = "validate",
        ["roundtrip"] = "roundtrip",
        ["search"] = "search",
        ["diff"] = "diff",
        ["script_functions"] = "script functions",
        ["script_check"] = "script check",
        ["script_unused_globals"] = "script unused-globals",
        ["script_unused_functions"] = "script unused-functions",
        ["script_null_locals"] = "script null-locals",
        ["script_complexity"] = "script complexity",
        ["script_callgraph"] = "script callgraph",
        ["script_reachable"] = "script reachable",
        ["script_api_usage"] = "script api-usage",
        ["script_semantic_diff"] = "script semantic-diff",
        ["script_duplicate_bodies"] = "script duplicate-bodies",
        ["script_modernize"] = "script modernize",
        ["script_format"] = "script format",
        ["script_to_lua"] = "script to-lua",
        ["script_conversion_notes"] = "script conversion-notes",
        ["script_decompile"] = "script decompile",
        ["script_bench"] = "script bench",
        ["script_verify"] = "script verify",
        ["repair_generated"] = "repair-generated",
        ["repair_audit_errors"] = "repair audit-errors",
        ["repair_portraits"] = "repair portraits",
        ["repair_reforged3"] = "repair reforged-3",
        ["game_file_shadows"] = "repair game-files",
        ["texture_audit"] = "texture audit",
        ["repair_game_files"] = "repair game-files",
        ["reforged3_check"] = "repair reforged-3",
        ["hero_lint"] = "hero lint",
        ["hero_generate"] = "hero generate",
        ["hero_install"] = "hero install",
        ["hero_roster"] = "hero roster",
        ["content_scaffold"] = "content scaffold",
        ["terrain_fill"] = "terrain fill",
        ["trigger_recover_from_script"] = "trigger recover-from-script",
        ["trigger_move"] = "trigger move",
        ["trigger_add_category"] = "trigger add-category",
        ["trigger_add_eca"] = "trigger add-eca",
        ["trigger_remove_eca"] = "trigger remove-eca",
        ["trigger_set_eca_enabled"] = "trigger set-eca-enabled",
        ["trigger_add"] = "trigger add",
        ["trigger_remove"] = "trigger remove",
        ["trigger_rename"] = "trigger rename",
        ["trigger_set_enabled"] = "trigger set-enabled",
        ["trigger_set_initially_on"] = "trigger set-initially-on",
        ["trigger_set_run_on_map_init"] = "trigger set-run-on-map-init",
        ["trigger_set_code"] = "trigger set-code",
        ["trigger_sync_bodies"] = "trigger sync-bodies",
        ["trigger_var_list"] = "trigger var list",
        ["trigger_var_add"] = "trigger var add",
        ["trigger_var_set"] = "trigger var set",
        ["trigger_var_remove"] = "trigger var remove",
        ["script_references"] = "script refs",
        ["terrain_info"] = "terrain info",
        ["terrain_corner_get"] = "terrain corner get",
        ["terrain_corner_set"] = "terrain corner set",
        ["placed_units_list"] = "unit list",
        ["placed_unit_get"] = "unit get",
        ["placed_doodad_get"] = "doodad get",
        ["strings_list"] = "strings list",
        ["strings_missing"] = "strings missing",
        ["strings_unused"] = "strings unused",
        ["strings_diff"] = "strings diff",
        ["strings_find"] = "strings find",
        ["strings_set"] = "strings set",
        ["imports_list"] = "imports list",
        ["triggers_read"] = "trigger read",
        ["placed_unit_set"] = "unit set",
        ["placed_unit_remove"] = "unit remove",
        ["placed_doodads_list"] = "doodad list",
        ["placed_doodad_set"] = "doodad set",
        ["placed_doodad_remove"] = "doodad remove",
        ["placed_stats"] = "placed stats",
        ["placed_missing_refs"] = "placed missing-refs",
        ["placed_fix_refs"] = "placed fix-refs",
        ["object_get"] = "object get",
        ["object_list"] = "object list",
        ["object_set"] = "object set",
        ["object_batch_set"] = "object batch-set",
        ["audit_ability_orders"] = "audit orders",
        ["object_new"] = "object new",
        ["object_search"] = "object search",
        ["object_noop_fields"] = "object noop-fields",
        ["object_deprecated"] = "object deprecated",
        ["object_fix_model_ext"] = "object fix-model-ext",
        ["object_rawcode_suggest"] = "object rawcode-suggest",
        ["object_clone"] = "object clone",
        ["object_migrate"] = "object migrate",
        ["object_bulk_set"] = "object bulk-set",
        ["object_export"] = "object export",
        ["object_import"] = "object import",
        ["object_rename"] = "object rename",
        ["audit_hero"] = "audit hero",
        ["audit_ability"] = "audit ability",
        ["audit_fidelity"] = "audit fidelity",
        ["audit_readiness"] = "audit readiness",
        ["bundle_unit"] = "bundle unit",
        ["render_model"] = "render-model",
        ["replay_summary"] = "replay",
        ["replay_diff"] = "replay diff",
        ["replay_players"] = "replay players",
        ["replay_timeline"] = "replay timeline",
        ["replay_find_map"] = "replay find-map",
        ["replay_stats"] = "replay stats",
        ["uabi_profile"] = "uabi-profile",
        ["doctor_check"] = "doctor check",
        ["doctor_inspect"] = "doctor inspect",
        ["doctor_schema"] = "doctor schema",
        ["doctor_compare"] = "doctor compare",
        ["doctor_fix"] = "doctor fix",
        ["script_leaks"] = "script leaks",
        ["script_lua_leaks"] = "script lua-leaks",
        ["script_lua_globals"] = "script lua-globals",
        ["script_lua_check"] = "script lua-check",
        ["script_lua_api"] = "script lua-api",
        ["script_lua_to_jass"] = "script lua-to-jass",
        ["leak_list"] = "leak list",
        ["leak_harness"] = "leak harness",
        ["leak_join"] = "leak join",
        ["leak_ab"] = "leak ab",
        ["leak_benchmark"] = "leak benchmark",
        ["leak_model"] = "leak model",
        ["port_unit"] = "port unit",
        ["quickstart"] = "quickstart",
        // docs_search is the read-only query over the bundled context, and rag search is its CLI
        // twin. rag_install and rag_status map to the rag subcommands of the same name.
        ["docs_search"] = "rag search",
        ["rag_install"] = "rag install",
        ["rag_status"] = "rag status",
        ["graph_neighbors"] = "rag neighbors",
        ["graph_hubs"] = "rag hubs",
        ["graph_path"] = "rag path",
        ["port_deps"] = "port deps",
        ["port_preview"] = "port preview",
        ["port_into_version"] = "port into-version",
        ["bundle_diff"] = "bundle diff",
        ["bundle_merge"] = "bundle merge",
        ["palette_doodad"] = "palette",
        ["place_doodad"] = "place doodad",
        ["place_grid"] = "place grid",
        ["place_scatter"] = "place scatter",
        ["place_region"] = "place region",
        ["place_unit"] = "place unit",
        ["place_start_location"] = "place start-location",
        ["place_item"] = "place item",
        ["camera_list"] = "camera list",
        ["camera_add"] = "camera add",
        ["camera_set"] = "camera set",
        ["camera_remove"] = "camera remove",
        ["camera_tour"] = "camera tour",
        ["ci_all"] = "ci all",
        ["ci_compat"] = "ci compat",
        ["ci_lint"] = "ci lint",
        ["ci_schema"] = "ci schema",
        ["ci_validate"] = "ci validate",
        ["pathing_paint"] = "pathing paint",
        ["pathing_export_png"] = "pathing export-png",
        ["pathing_import_png"] = "pathing import-png",
        ["pathing_validate"] = "pathing validate",
        ["map_info_get"] = "map-info get",
        ["map_info_set"] = "map-info set",
        ["player_list"] = "player list",
        ["player_set_force"] = "player set-force",
        ["player_set_name"] = "player set-name",
        ["player_set_color"] = "player set-color",
        ["player_set_race"] = "player set-race",
        ["force_list"] = "force list",
        ["force_set_flags"] = "force set-flags",
        ["force_rename"] = "force rename",
        ["force_set_players"] = "force set-players",
        ["gamedata_schema_diff"] = "gamedata schema-diff",
        ["gamedata_sources"] = "gamedata sources",
        ["gamedata_export_schemas"] = "gamedata export-schemas",
        ["gamedata_history"] = "gamedata history",
        ["gamedata_changelog"] = "gamedata changelog",
        ["gamedata_field_lookup"] = "gamedata field-lookup",
        ["gamedata_bounds"] = "gamedata bounds",
        ["gamedata_enum"] = "gamedata enum",
        ["gamedata_coverage"] = "gamedata coverage",
        ["bench_schema_coverage"] = "bench schema-coverage",
        ["bench_compat"] = "bench compat",
        ["bench_leaks"] = "bench leaks",
        ["bench_open"] = "bench open",
        ["bench_perf_gate"] = "bench perf-gate",
        ["library_scan"] = "library scan",
        ["library_audit"] = "library audit",
        ["library_validate"] = "library validate",
        ["library_compare"] = "library compare",
        ["library_report"] = "library report",
        ["map_compat"] = "compat",
        ["compat_matrix"] = "compat matrix",
        ["compat_explain"] = "compat explain",
        ["region_list"] = "region list",
        ["region_remove"] = "region remove",
        ["region_create"] = "region create",
        ["region_to_rect"] = "region to-rect",
        ["region_validate"] = "region validate",
        ["new_map"] = "new",
        ["terrain_stats"] = "terrain stats",
        ["terrain_audit"] = "terrain audit",
        ["terrain_optimize"] = "terrain optimize",
        ["terrain_deform"] = "terrain deform",
        ["terrain_export_heightmap"] = "terrain export-heightmap",
        ["terrain_import_heightmap"] = "terrain import-heightmap",
        ["terrain_smooth"] = "terrain smooth",
        ["terrain_cliff"] = "terrain cliff",
        ["terrain_ramp"] = "terrain ramp",
        ["terrain_paint"] = "terrain paint",
        ["terrain_water"] = "terrain water",
        ["terrain_blight"] = "terrain blight",
        ["sound_import_events"] = "sound import",
        ["sound_list"] = "sound list",
        ["sound_add"] = "sound add",
        ["sound_set"] = "sound set",
        ["sound_remove"] = "sound remove",
        ["sound_optimize"] = "sound optimize",
        ["trigger_catalog_list"] = "trigger catalog list",
        ["editor_catalog_list"] = "editor catalog list",
        ["editor_catalog_get"] = "editor catalog get",
        ["trigger_catalog_describe"] = "trigger catalog describe",
        ["trigger_to_script"] = "trigger to-script",
        ["trigger_diff"] = "trigger diff",
        ["trigger_lint"] = "trigger lint",
        ["trigger_export"] = "trigger export",
        ["trigger_dead"] = "trigger dead",
        ["target_get"] = "target",
        ["target_set"] = "target set",
        ["target_list"] = "target list",
        ["mpq_verify"] = "mpq verify",
        ["mpq_listfile"] = "mpq listfile",
        ["mpq_name_recover"] = "mpq name-recover",
        ["mpq_strip_bookkeeping"] = "mpq strip-bookkeeping",
        ["mpq_bytes_diff"] = "mpq bytes-diff",
        ["mpq_rebuild"] = "mpq rebuild",
        ["mpq_merge"] = "mpq merge",
        ["mpq_add"] = "mpq add",
        ["mpq_remove"] = "mpq remove",
        ["mpq_remove_many"] = "mpq remove-many",
        ["mpq_extract_all"] = "mpq extract-all",
        ["changelog"] = "changelog",
        ["mcp_export_verify"] = "export verify",
        ["version_info"] = "version",    };

    // MCP tools that intentionally have no CLI verb. `error_codes` reports the set the surface can
    // raise and `file_extract` writes one archive entry, both of which are protocol or agent work
    // rather than something a person runs from a shell.
    private static readonly HashSet<string> McpOnly = new(StringComparer.Ordinal)
    {
        "error_codes",
        "file_extract",
    };

    // CLI commands that intentionally have no MCP tool (local dev / query utilities).
    private static readonly HashSet<string> CliOnly = new(StringComparer.Ordinal)
    {
        // Measures a local audio file. The map-facing sound tools have MCP twins, this one is a
        // prep step for sourced clips and has no map to act on.
        "sound analyze",
        "sound trim",
        // Downloads the corpus without indexing it. rag search is the agent-facing twin of
        // docs_search, and rag install and rag status have tools, so only the fetch is CLI only.
        "rag dataset",
        "gamedata schema",
        "gamedata schema-index",
        "render", "bundle object",
        // Lossless animation-key dedup on a binary model. Same blast radius as the other model
        // rewrites, so it stays a CLI verb an operator runs deliberately.
        "model keys",
        "script functions", "extract", "convert",
        "repair generated-heroes", "repair reforged-3",
        // A structural edit to binary model assets, deliberately kept off the agent surface.
        // It rewrites imported .mdx files, a clean parse is not proof the game renders them,
        // and the result has to be play-tested before it is distributed.
        "repair portraits",
        // Rewrites the DataA to DataF selector on levelled object data across the whole map in
        // one pass. It exists to undo damage an earlier version of this tool did, so it is an
        // operator's repair with a blast radius rather than an edit an agent should reach for,
        // and its result belongs in a diff before it is shipped.
        "repair data-pointers",
        // Rewrites the map script and adds a bundled model, a whole-map repair whose result has to
        // be play-tested. Agents see the same findings read-only through audit_map's missing-model
        // check, so nothing is hidden from the agent surface, only the bulk write is.
        "repair model-paths",
        // Rewrites every unit type's ability list and injects code into main, a whole-map change
        // to how units get their abilities that has to be play-tested in multiplayer.
        "repair uabi-runtime",
        "repair audit-errors",
        "repair preload",
        // Writes roughly 1,200 files of base game data to a directory the operator names, to be
        // committed and diffed across patches. It is about the install rather than about a map,
        // and it is a bulk filesystem write, which is the same reason extract and convert sit
        // here rather than on the agent surface.
        "gamedata snapshot",
        // The server itself and the commands that register it with AI apps. They are how the MCP
        // surface is reached, not map operations, so there is nothing for a tool to mirror.
        "mcp serve", "mcp install", "mcp uninstall", "mcp config", "mcp clients", "mcp doctor",
        "mcp version", "mcp help",
        // Dumps the tool catalog the server itself builds, so it is about the surface rather
        // than about a map and there is no map operation for a tool to mirror.
        "mcp tools",
        "target clear",
        // Writes an image to a path on this machine, so the output is a local file rather
        // than an answer. Same reason as extract.
        "render",
        // The generalisation of bundle_unit to any object kind. The unit form is what a
        // caller actually reaches for, and both would return the same shape.
        "bundle object",
        // Moves opaque bytes between the filesystem and the archive. A local file
        // operation rather than map semantics an agent reasons about.
        "extract",
        // Disk to disk asset conversion. Neither side is a map, so there is no map for an
        // agent to act on.
        "convert",
        // Repair utility, regenerates the preplaced-widget creation script. Placement
        // already runs it automatically (CommitUnits), so MCP needs no separate tool.
        "place sync",
        // Repair utility, restores declarations a port left commented out, so the script
        // compiles again. Porting now gates on this automatically, so it is only ever needed
        // for a map produced before the gate existed.
        "script repair",
        // Debug tool, instruments an already-ported map with BJDebugMsg calls so the running game,
        // not an agent, reports where its cast chain stops. A one-off local investigation aid over
        // a disposable copy of a map, not something an agent drives through MCP.
        "debug wiring",
        // Raw byte write from a disk path, the exact counterpart of 'extract' (also CLI-only).
        // Both sides of that pair move opaque bytes between the filesystem and an archive, a
        // local file operation rather than map semantics an agent would reason about.
        "file set",
        // The bulk form of file set. The same local byte movement, so the same reasoning applies.
        "file set-many",
        // Container-level archive inspection. These read MPQ internals (storage flags, hash slot
        // classification) to explain why a map that looks correct behaves wrongly. Diagnostics for
        // whoever is debugging the toolchain, not map semantics an agent acts on.
        "mpq-diff", "mpq-hash",
        // Samples a live Warcraft III process to tell a spin from a stall. Needs a running game on
        // this machine, so it is inherently local and cannot be driven remotely.
        "debug game-hang",
        "debug trace-load",
        // Read-only analysis of a target map's hero integration requirements.
        "contract",
        // Writes a definition folder to disk. Local file output like 'extract'. That reason is
        // true of export and was wrong about the other two, which are now wired. 'hero install'
        // produces an edited MAP, which is exactly what the other write tools produce, and
        // 'hero lint' returns findings rather than writing anything. If the hero definition
        // format is the centre of this tool, an agent has to be able to check one and install it.
        "hero export",
        // Launches the real game on this machine. Inherently local.
        "test-load",
        // Heuristic script analysis for non-terminating loops. Reports candidates to read.
        "script loops",
        // Roots for a reachability pass. Analysis output for whoever builds that pass.
        "script roots",
        // Reachability-based function removal. A repair utility like 'script repair'.
        "script strip",
        // Generates the two reference documents into local files, so it is about the tool surface
        // rather than about a map, the same reason 'mcp tools' is here. The guard test regenerates
        // both documents in memory instead, so the agent surface needs no docs tool.
        "docs",
        // Replaces the running program's own files from a GitHub release. It is about the install
        // rather than about a map, and it overwrites the exe itself, so an agent never drives it.
        "update",
        // Writes the current user's registry to add an Explorer right-click entry. A local machine
        // setting, not a map operation, and Windows only.
        "associate",
    };

    // The real MCP tool names, read straight from the [McpServerTool] attributes the
    // stdio exe serves (the ExpectedTools test proves these match the live server).
    private static HashSet<string> RealMcpTools() =>
        new[] { typeof(Wc3Tools), typeof(Wc3Context) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
                        | BindingFlags.Static | BindingFlags.Instance))
            .Select(m => m.GetCustomAttribute<McpServerToolAttribute>())
            .Where(a => a is not null)
            .Select(a => a!.Name!)
            .ToHashSet(StringComparer.Ordinal);

    // Every leaf command path in the real CLI tree, e.g. "terrain deform".
    private static IEnumerable<string> LeafPaths(Command cmd, string prefix)
    {
        var subs = cmd.Subcommands;
        // A command with its own handler is callable even when it also has subcommands, as
        // 'audit <map>' is beside 'audit hero'.
        if (prefix.Length > 0 && (subs.Count == 0 || cmd.Handler is not null)) yield return prefix;
        if (subs.Count == 0) yield break;
        foreach (var child in subs)
        {
            var next = prefix.Length == 0 ? child.Name : $"{prefix} {child.Name}";
            foreach (var p in LeafPaths(child, next))
                yield return p;
        }
    }

    private static HashSet<string> RealCliLeaves() =>
        LeafPaths(Wc3Ctl.Program.BuildRoot(), "").ToHashSet(StringComparer.Ordinal);

    // Two lines of this tool were merged, and each had added an 'audit' command, a 'file set'
    // command and an MCP tool named unit_abilities in its own shape. The parser keeps one of two
    // same-named siblings without an error, and the sets above fold duplicates away, so nothing
    // else here would notice the second one vanishing.
    [Fact]
    public void No_two_cli_commands_or_mcp_tools_share_a_name()
    {
        var clashes = new List<string>();
        void Walk(Command cmd, string path)
        {
            foreach (var g in cmd.Subcommands.GroupBy(c => c.Name, StringComparer.Ordinal).Where(g => g.Count() > 1))
                clashes.Add($"'{(path.Length == 0 ? "" : path + " ")}{g.Key}' is defined {g.Count()} times");
            foreach (var c in cmd.Subcommands) Walk(c, path.Length == 0 ? c.Name : $"{path} {c.Name}");
        }
        Walk(Wc3Ctl.Program.BuildRoot(), "");

        clashes.AddRange(new[] { typeof(Wc3Tools), typeof(Wc3Context) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
            .Select(m => m.GetCustomAttribute<McpServerToolAttribute>()?.Name)
            .Where(n => n is not null)
            .GroupBy(n => n!, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => $"MCP tool '{g.Key}' is defined {g.Count()} times"));

        Assert.True(clashes.Count == 0, string.Join("\n", clashes));
    }

    [Fact]
    public void Mapping_covers_exactly_the_real_mcp_tool_set()
    {
        // Adding/removing an MCP tool forces a conscious update to this parity map.
        Assert.Equal(
            RealMcpTools().Where(n => !McpOnly.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToArray(),
            ToolToCliPath.Keys.OrderBy(n => n, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Every_mcp_tool_has_a_real_cli_command()
    {
        var cli = RealCliLeaves();
        foreach (var (tool, path) in ToolToCliPath)
            Assert.True(cli.Contains(path),
                $"MCP tool '{tool}' maps to CLI path '{path}', which does not exist in the CLI tree.");
    }

    [Fact]
    public void Every_cli_command_is_mapped_or_allowlisted()
    {
        var mapped = ToolToCliPath.Values.ToHashSet(StringComparer.Ordinal);
        foreach (var path in RealCliLeaves())
            Assert.True(mapped.Contains(path) || CliOnly.Contains(path),
                $"CLI command '{path}' has no MCP tool and is not in the CliOnly allowlist. " +
                "Either wire an MCP tool for it, or add it to CliOnly.");
    }
}
