"""Generate the offline diagrams. Optional arguments: tree directory and strings file."""
import html
import json
import re
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).parent
catalog = json.loads((ROOT / 'catalog.json').read_text(encoding='utf8'))
BASE_URL = 'https://raw.githubusercontent.com/SiegeEngineers/aoe2techtree/' + catalog['Revision'] + '/data/'


def load(path, local_path):
    if local_path:
        raw = Path(local_path).read_bytes()
    else:
        with urllib.request.urlopen(BASE_URL + path, timeout=30) as response:
            raw = response.read()
    return json.loads(raw)


localized_strings = load('locales/en/strings.json', sys.argv[2] if len(sys.argv) > 2 else None)


def name(node) -> str:
    text = localized_strings[str(node['name_string_id'])]
    return ' '.join(html.unescape(re.sub('<[^>]+>', ' ', text)).split())


def entry(node, column: int, row: int, parent: int = -1):
    return dict(Name=name(node), Kind=node['use_type'], Missing=node['node_status'] == 'NotAvailable',
                X=column, Y=row, Parent=parent)


def find_parent_row(grid, node_index, node, column: int, row: int) -> int:
    # Only the first occupied slot above this node can be its parent.
    for previous_row in range(row - 1, -1, -1):
        above_key = grid[previous_row][column]
        if not above_key:
            continue

        above_node = node_index[above_key]
        if (node['link_id'], node['link_node_type']) == (above_node['node_id'], above_node['node_type']):
            return previous_row
        break

    return -1


def diagram(civilization: str):
    filename = civilization.upper() + '.json'
    local_path = Path(sys.argv[1]) / filename if len(sys.argv) > 1 else None
    tree = load('trees/' + filename, local_path)
    node_index = {node['id']: node for node in tree['units_techs']}
    buildings_by_id = {node['node_id']: node for node in tree['buildings']}
    pages = []
    all_buildings = []
    building_counts_by_age = [0] * 4

    for building in tree['buildings']:
        age = building['age_id'] - 1
        buildings_in_age = building_counts_by_age[age]
        all_buildings.append(entry(building, buildings_in_age // 2, age * 2 + buildings_in_age % 2))
        building_counts_by_age[age] += 1

        nodes = []
        grid = building['grid']
        for row, row_slots in enumerate(grid):
            for column, node_key in enumerate(row_slots):
                if not node_key:
                    continue
                node = node_index[node_key]
                parent_row = find_parent_row(grid, node_index, node, column, row)
                assert node['age_id'] == row // 2 + 1
                nodes.append(entry(node, column, row, parent_row))

        if nodes:
            prerequisite = buildings_by_id.get(building['link_id'])
            pages.append(dict(
                Title=name(building), Age=age,
                Requires=name(prerequisite) if prerequisite else '',
                Missing=building['node_status'] == 'NotAvailable', Nodes=nodes,
            ))

    pages.append(dict(Title='All buildings', Age=-1, Nodes=all_buildings))
    assert sum(len(page['Nodes']) for page in pages) == len(tree['buildings']) + len(tree['units_techs'])
    return pages


trees = {civilization: diagram(civilization) for civilization in catalog['Cards']}
(ROOT / 'trees.json').write_text(json.dumps(trees, ensure_ascii=False, separators=(',', ':')), encoding='utf8')
print(len(trees), 'trees')
