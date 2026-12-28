set -eu
(cd isla;godot --headless --script ExportarMaga.gd -- ../assets/Lila.bin)
TASK=ocaso I=3 P=pruebas/estudio bash render
