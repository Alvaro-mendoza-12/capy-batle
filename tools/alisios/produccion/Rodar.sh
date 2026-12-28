#!/bin/bash
set -eu
mkdir -p assets film prev pruebas
python3 Pistas.py
(cd isla; godot --headless --script CineNova.gd -- "$PWD/../assets")
