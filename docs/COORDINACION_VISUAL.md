# Coordinación del rediseño visual

La compilación de prueba 0.6.0 salió de D:\Unity\CapyRedesign\unity_project. La rama es visual-fotograma y la revisión probada es dd998d9, a partir de la copia base 2d5c8c8. Esta versión abrió en Windows y Android, pasó 19 pruebas EditMode y 21 PlayMode, y se verificó en pantalla la fusión táctil, la pausa y el modo Dos torres. Los paquetes están en playtest.

La revisión contiene los atlas de CapyStory/Cels, los fondos, la presentación de PortraitMatch, la dirección visual del disparo y la configuración de importación. Los dibujos fuente y el orden de exposición están en D:\Unity\CapyRedesign\art_source. El parche binario está en D:\Unity\CapyRedesign\dist.

## Estado de la integración con los cambios de E

Se probó la unión en D:\Unity\CapyMergeCandidate. Allí se combinaron los cambios coincidentes en CapyArtImporter, UnitCombatController, PortraitMatch.Modes y PortraitMatch.Story. El resto del parche se aplicó sobre una copia del proyecto de E tomada mientras el trabajo paralelo continuaba.

Unity informó referencias sin resolver en la copia de integración. Entre ellas figuran el campo _audioManager, los campos de rango de UnitView y los usos de preserveAspect sobre RawImage. LivingLobby también requiere que se decida si conserva su textura de niebla o usa las capas de vapor nuevas. El diagnóstico está en D:\Unity\CapyRedesign\qa\Merge-EditMode.log. El proyecto activo de E conserva sus fuentes. La versión entregada para las pruebas usa la rama visual verificada por separado.

