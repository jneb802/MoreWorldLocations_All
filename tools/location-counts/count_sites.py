"""Count the sites of the game's own places in new worlds, with and without the mod.

A place fails when it has less than --share percent of its sites without the mod and lost more than two sites.
Exit code 1 means at least one place fails.

Preparation, on Linux:
1. Copy a dedicated server to SERVER, add BepInEx, and leave BepInEx/plugins empty.
2. Put the plugins that every world needs in COMMON: Jotunn, JsonDotNET, YamlDotNet and SiteList.dll.
   SiteList.csproj shows its build command.
3. Put the complete package of the mod in MOD. SERVER, COMMON, MOD and OUT must be on the same disk.

Usage:
    python3 count_sites.py --server SERVER --common COMMON --mod MOD --out OUT SEED [SEED ...]

Use at least three seeds: single seeds differ much. A finished world in OUT is not made again, so use a new
OUT folder for each build. Each world takes about four minutes and 1.5 GB of memory. The servers are private,
use UDP ports from --port upward and stop when the list is written.
"""
import argparse
import collections
import concurrent.futures
import os
import pathlib
import secrets
import shutil
import struct
import subprocess
import sys
import time

WORLD_VERSION = 42  # Valheim 1.0.32. A wrong version gives a world with another seed, which the check below finds.
OURS = ("MWL_", "BFD_", "CD_", "MC_")  # The last three are our dungeons.


def seed_number(text):
    """The game's stable hash of the seed name."""
    first = second = 5381
    for i in range(0, len(text), 2):
        first = ((first << 5) + first ^ ord(text[i])) & 0xFFFFFFFF
        if i + 1 < len(text):
            second = ((second << 5) + second ^ ord(text[i + 1])) & 0xFFFFFFFF
    return (first + second * 1566083941) & 0xFFFFFFFF


def write_world(save, name, seed):
    folder = save / "worlds_local" / name
    folder.mkdir(parents=True)
    text = lambda value: bytes([len(value)]) + value.encode()
    data = struct.pack("<I", WORLD_VERSION) + text(name) + text(seed)
    data += struct.pack("<IqIBII", seed_number(seed), secrets.randbits(31), 2, 0, 0, 0)
    (folder / "_main.0.fwl2").write_bytes(struct.pack("<I", len(data)) + data)


def make_world(args, number, mod, seed):
    kind = "mod" if mod else "none"
    result = args.out / f"{kind}_{seed}.tsv"
    if not result.exists():
        server = args.out / f"server_{kind}_{seed}"
        shutil.rmtree(server, ignore_errors=True)
        plugins = server / "BepInEx" / "plugins"
        # Hard links keep the copies small. The configuration is a real copy, because the server writes to it.
        shutil.copytree(args.server, server, copy_function=os.link)
        config = server / "BepInEx" / "config"
        if config.exists():
            shutil.rmtree(config)
            shutil.copytree(args.server / "BepInEx" / "config", config)
        shutil.copytree(args.common, plugins / "common", copy_function=os.link)
        if mod:
            shutil.copytree(mod, plugins / "mod", copy_function=os.link)
        name = f"count{number}"
        write_world(server / "save", name, seed)
        environment = dict(
            os.environ, SITE_LIST=str(result), SteamAppId="892970", LD_PRELOAD="libdoorstop_x64.so",
            LD_LIBRARY_PATH="./doorstop_libs:./linux64", DOORSTOP_ENABLED="1",
            DOORSTOP_TARGET_ASSEMBLY="./BepInEx/core/BepInEx.Preloader.dll")
        command = ["./valheim_server.x86_64", "-nographics", "-batchmode", "-name", name, "-world", name,
                   "-port", str(args.port + 5 * number), "-password", secrets.token_hex(8), "-public", "0",
                   "-savedir", str(server / "save")]
        process = subprocess.Popen(command, cwd=server, env=environment, stdin=subprocess.DEVNULL,
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        end = time.time() + 1200
        while process.poll() is None and not result.exists() and time.time() < end:
            time.sleep(1)
        process.kill()
        process.wait()
        log = server / "BepInEx" / "LogOutput.log"
        if log.exists():
            shutil.copy(log, args.out / f"{kind}_{seed}.log")
        shutil.rmtree(server)
    if not result.exists():
        sys.exit(f"No list for {kind} {seed}. Read {args.out}/{kind}_{seed}.log")
    lines = result.read_text().splitlines()
    if lines[0] != "seed\t" + seed:
        sys.exit(f"{result} has another seed. Check WORLD_VERSION.")
    return collections.Counter(line.split("\t")[0] for line in lines[1:])


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for name in ("server", "common", "mod", "out"):
        parser.add_argument("--" + name, required=True, type=lambda value: pathlib.Path(value).resolve())
    parser.add_argument("--share", type=int, default=70)
    parser.add_argument("--port", type=int, default=2700)
    parser.add_argument("--jobs", type=int, default=4)
    parser.add_argument("seeds", nargs="+", metavar="SEED")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)

    jobs = [(mod, seed) for seed in args.seeds for mod in (None, args.mod)]
    with concurrent.futures.ThreadPoolExecutor(args.jobs) as pool:
        counts = list(pool.map(lambda job: make_world(args, job[0], *job[1]), enumerate(jobs)))
    failed = False
    for index, seed in enumerate(args.seeds):
        before, after = counts[2 * index], counts[2 * index + 1]
        game = [name for name in before if not name.startswith(OURS)]
        ours = [count for name, count in after.items() if name.startswith(OURS)]
        print(f"World {index + 1}: the game's sites {sum(before[n] for n in game)} without the mod, "
              f"{sum(after[n] for n in game)} with it. Our sites {sum(ours)}, our places {len(ours)}.")
        for name in sorted(game):
            if after[name] * 100 < before[name] * args.share:
                fail = before[name] - after[name] > 2
                failed |= fail
                print(f"  {'FAIL' if fail else 'low '} {name}: {before[name]} to {after[name]}")
    print("FAIL" if failed else "PASS")
    return failed


if __name__ == "__main__":
    sys.exit(main())
