"""Comprobación estática del contrato entre reglas de campaña y archivos de datos."""
import json
import re
from pathlib import Path
root=Path(__file__).resolve().parents[3]
unity=root/'unity_project/Assets/_Project'
data=json.loads((root/'data/balance_curves.json').read_text())
assert data==json.loads((unity/'Resources/CapyData/balance_curves.json').read_text())
code=(unity/'Scripts/Economy/EconomyAndOfflineManager.cs').read_text()
rules=data['match_rules']
assert float(re.search(r'MaxMatchMana = (\d+)f',code)[1])==rules['max_match_mana']==180
assert 'int accel = summonsInMatch >= 4 ? (summonsInMatch - 3) * 5 : 0;' in code
assert 'Mathf.Min(MaxMatchMana, 10f + (10f * summonsInMatch) + accel)' in code
for n in range(40):
    expected=rules['summon_base_cost']+rules['summon_step_cost']*n
    expected+=max(0,n-rules['summon_extra_after'])*rules['summon_extra_step']
    price=min(180,10+10*n+(n-3)*5 if n>=4 else 10+10*n)
    assert price==min(rules['max_match_mana'],expected)
    if n in [0,5,12,13,14,39]:
        print('Invocación',n+1,'maná',price)
upgrades=[int(x) for x in re.search(r'UpgradeCosts = \{ (.*?) \}',code)[1].split(',')]
assert upgrades+[0]==[s['upgrade_cost_mana'] for s in data['summon_level_odds']]
print('OK · 40 precios de invocación, topes, niveles de mejora y dos archivos coincidentes')
