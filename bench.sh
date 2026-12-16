#!/usr/bin/env bash
# Runs the benchmarks with the isolated toolchain in ./.dotnet (never touches ~/.dotnet).
#   ./bench.sh                         all of group A/B on net10.0 vs net11.0 (long: ~1h+)
#   ./bench.sh --filter '*Json*'       any BenchmarkDotNet args pass through
#   ./bench.sh --verify                group D: correctness probe on both runtimes
#   ./bench.sh --rtasync [bdn args]    group C: runtime-async=on build, net11.0 only
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export DOTNET_ROOT="$here/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
cd "$here"

if [[ "${1:-}" == "--verify" ]]; then
  dotnet build Bench -c Release -v q -nologo >/dev/null
  for tfm in net10.0 net11.0; do
    echo "=== $tfm ==="
    dotnet run --no-build -c Release --project Bench -f "$tfm" -- --verify
  done
  exit 0
fi

if [[ "${1:-}" == "--rtasync" ]]; then
  shift
  [[ " $* " == *" --filter "* ]] || set -- --filter '*' "$@"
  exec dotnet run -c Release --project RtAsync -f net11.0 -- "$@"
fi

[[ " $* " == *" --filter "* ]] || set -- --filter '*' "$@"
exec dotnet run -c Release --project Bench -f net11.0 -- "$@"
