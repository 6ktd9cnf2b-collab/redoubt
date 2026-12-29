"""Check the complete engine log, including errors after the game test finished."""

import argparse
from pathlib import Path
import subprocess
import sys


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("game", type=Path, help="Redoubt executable inside the app bundle")
    parser.add_argument("--practice", action="store_true", help="use the offscreen Metal test app")
    args = parser.parse_args()
    cmd = [args.game, "--headless"]
    if args.practice:
        cmd += ["--rendering-method", "forward_plus", "--rendering-driver", "metal",
                "--windowed", "--resolution", "1440x900", "--", "--freie-uebung",
                "--fensterstart", "--nativ-3d"]
        success = "FREIE ÜBUNG OK"
    else:
        cmd += ["--", "--pakettest"]
        success = "PAKETTEST OK"
    run = subprocess.run([*cmd, "--speicherstress"], stdout=subprocess.PIPE,
                         stderr=subprocess.STDOUT, text=True, timeout=600)
    sys.stdout.write(run.stdout)
    if (run.returncode or success not in run.stdout or "SPEICHERSTRESS aktiv" not in run.stdout
            or (args.practice and "Metal " not in run.stdout)
            or "ERROR:" in run.stdout or "Handle is not initialized" in run.stdout):
        sys.exit("Speichertest fehlgeschlagen")


if __name__ == "__main__":
    main()
