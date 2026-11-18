#!/bin/zsh
# Abre Night Shift en Mac con el puente del control USB (Acer NGR200). En Windows no hace falta.
AQUI="${0:A:h}"
ENTORNO="$HOME/Library/Caches/nightshift_control_venv"
if [ ! -x "$ENTORNO/bin/python" ]; then
  python3 -m venv "$ENTORNO" && "$ENTORNO/bin/pip" -q install pyusb libusb-package || exit 1
fi
open -n "$AQUI/../../NightShift/Builds/NightShift.app" --args -padBridge
exec "$ENTORNO/bin/python" -I "$AQUI/puente_control.py"
