"""Rebuild Scout's English catalog with Python 3.9+ and no extra packages."""
import hashlib
import html
import json
import re
import sys
import urllib.request
from pathlib import Path

REVISION = 'e56728e76b7d08301fba7b18d5f16bc8554c109a'
BASE_URL = f'https://raw.githubusercontent.com/SiegeEngineers/aoe2techtree/{REVISION}/data/'

def fetch(path: str, digest: str, arg_index: int):
    if len(sys.argv) > arg_index:
        raw = Path(sys.argv[arg_index]).read_bytes()
    else:
        with urllib.request.urlopen(BASE_URL + path, timeout=30) as response:
            raw = response.read()
    if hashlib.sha256(raw).hexdigest() != digest:
        raise ValueError('Unexpected version of ' + path)
    return json.loads(raw)


source_data = fetch('data.json','e21b3d22d5101257a62fc6298377314852f929c12b0c997a9e986919658fd460',1)
localized_strings = fetch('locales/en/strings.json','94f3077c8011ef3e57a2012d9cc7158499257b4c2dc8e5382c77e007249618b3',2)
BLACKSMITH_LINES = [[67,68,75],[199,200,201],[74,76,77],[81,82,80],[211,212,219]]
OTHER_TECH_IDS = [435,437,377]
UNIT_LINES = {
    'Militia':[74,75,77,473,567], 'Spearman':[93,358,359], 'Archer':[4,24,492],
    'Skirmisher':[7,6], 'Cavalry archer':[39,474], 'Scout':[448,546,441],
    'Knight':[38,283,569], 'Camel':[329,330], 'Ram':[1258,422,548],
    'Mangonel':[280,550,588], 'Scorpion':[279,542]
}
# Use the strongest available variant for each slot. A regional alternative
# is identified by name, without claiming identical stats.
REGIONAL_VARIANTS = {
    'Militia':[[1793],[2550,2588,2552,2554]], 'Skirmisher':[[1155]],
    'Cavalry archer':[[2700,2701],[873,875]], 'Scout':[[1707],[751,753,752]],
    'Knight':[[1813],[1944,1946]], 'Camel':[[207]],
    'Ram':[[1744,1746]], 'Mangonel':[[1904,1907]], 'Scorpion':[[1962]]
}
REGIONAL_UNIT_IDS = [1134, 1372, 1903, 2701, 875, 752, 1707, 1813, 207, 1155, 1793, 1946, 1746, 1907, 2554]


def unit(unit_id: int) -> str:
    definition = source_data['data']['Unit'][str(unit_id)]
    help_string_id = definition['LanguageNameId'] + 21000
    return re.search(r'<b>(.*?)</b>', localized_strings[str(help_string_id)]).group(1)


def tech(tech_id: int) -> str:
    internal_name = source_data['data']['Tech'][str(tech_id)]['internal_name']
    return internal_name.replace('Iron casting', 'Iron Casting')


def card(civilization):
    text = html.unescape(localized_strings[str(civilization['help_string_id'])]).replace('<br>', '\n')
    description_sections = re.split(r'<b>(?:Unique Units?|Unique Techs|Team Bonus):</b>', text)
    intro_section, units, techs, team = [
        '\n'.join(line.strip() for line in part.splitlines() if line.strip())
        for part in description_sections
    ]
    role, bonuses = intro_section.split('\n', 1)
    assert all([role, bonuses, units, techs, team]) and '<' not in ''.join(description_sections)

    available_units = set(civilization['Unit'])
    available_techs = set(civilization['Tech'])
    highest_available_units = []
    missing_unit_upgrades = []
    unavailable_unit_lines = []
    for line_name, standard_ids in UNIT_LINES.items():
        # The first available regional path takes precedence over the standard line.
        upgrade_path = next(
            (variant for variant in REGIONAL_VARIANTS.get(line_name, [])
             if available_units.intersection(variant)),
            standard_ids,
        )
        available_units_in_line = [unit_id for unit_id in upgrade_path if unit_id in available_units]
        if not available_units_in_line:
            highest_available_units.append('No line')
            unavailable_unit_lines.append(line_name)
            continue

        highest_unit = available_units_in_line[-1]
        highest_available_units.append(unit(highest_unit))
        missing_upgrades = upgrade_path[upgrade_path.index(highest_unit) + 1:]
        missing_unit_upgrades.extend(unit(unit_id) for unit_id in missing_upgrades)

    def missing(tech_ids):
        return ', '.join(tech(tech_id) for tech_id in tech_ids if tech_id not in available_techs) or 'None'

    return dict(
        Role=role, Bonuses=bonuses, Units=units, Unique=techs, Team=team,
        Smith=missing(sum(BLACKSMITH_LINES, [])),
        Armor=[missing(tech_ids) for tech_ids in BLACKSMITH_LINES],
        Other=missing(OTHER_TECH_IDS), Caps=highest_available_units, Gaps=', '.join(missing_unit_upgrades) or 'None',
        Absent=', '.join(unavailable_unit_lines) or 'None',
        Regional=', '.join(unit(unit_id) for unit_id in REGIONAL_UNIT_IDS if unit_id in available_units) or '—',
    )


cards = {name: card(civilization) for name, civilization in source_data['civs'].items()}
assert len(cards) == 56
Path(__file__).with_name('catalog.json').write_text(json.dumps(
    dict(Revision=REVISION, Lines=list(UNIT_LINES), Cards=cards),
    ensure_ascii=False, indent=2) + '\n', encoding='utf8')
print(len(cards), 'civilizations')
