set -eu
mkdir -p assets pruebas salida
python3 CamaraEstudio.py
(cd isla;godot --headless --script ExportarPoderes.gd -- ../assets/poderes.bin ../assets/camaras.json)
TASK=titanes P=pruebas/estudio bash render
