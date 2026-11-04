#!/usr/bin/env python3
"""Puente para probar Night Shift en Mac con un control USB en modo Xbox (XInput), como el Acer NGR200.

macOS no reconoce esos controles. Este script lo lee por USB y manda su estado al juego
(NightShift_PadBridge.cs). En Windows no hace falta: Unity detecta el control directamente.
"""
import socket
import sys

import libusb_package
import usb.core
import usb.util

VENDOR, PRODUCT = 0x0502, 0x1305  # Acer NGR200
DESTINO = ("127.0.0.1", 47777)
REENVIO_MS = 100  # reenvía aunque nada cambie, por si el juego arrancó después


def main():
    control = usb.core.find(idVendor=VENDOR, idProduct=PRODUCT, backend=libusb_package.get_libusb1_backend())
    if control is None:
        sys.exit("No encontré el control. Revisa el cable USB.")
    usb.util.claim_interface(control, 0)
    salida = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    print("Control conectado. Déjame abierto mientras juegas; Ctrl+C para salir.", flush=True)
    ultimo = bytes(12)
    try:
        while True:
            try:
                paquete = bytes(control.read(0x81, 32, timeout=REENVIO_MS))
                if len(paquete) >= 14 and paquete[0] == 0 and paquete[1] == 0x14:
                    ultimo = paquete[2:14]  # botones, gatillos y palancas
            except usb.core.USBTimeoutError:
                pass
            salida.sendto(ultimo, DESTINO)
    except KeyboardInterrupt:
        pass
    finally:
        usb.util.release_interface(control, 0)


if __name__ == "__main__":
    main()
