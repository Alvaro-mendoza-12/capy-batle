#!/bin/bash
set -eu
mkdir -p film assets/juego salida
(cd isla; godot --headless --script Duelo.gd -- "$PWD/../assets/juego")
PARTIDA=1 W=1024 FILM=film/duelo.mp4 bash cine
python3 SonidoDuelo.py
ffmpeg -nostdin -loglevel error -i film/duelo.mp4 -i film/duelo.wav -map 0:v -map 1:a -c:v copy -c:a aac -b:a 128k -movflags +faststart -y salida/Contrarrestar.mp4
python3 -c 'exec(open("ValidarVideos.py").read().split("from Pistas import")[0]);leer("salida/Contrarrestar.mp4",230)'
