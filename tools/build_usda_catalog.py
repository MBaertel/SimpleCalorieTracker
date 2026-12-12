"""
Builds Infrastructure/Resources/usda-foods.json.gz, the raw-ingredient catalog the app seeds its database with.

Source: USDA FoodData Central (public domain), the Foundation Foods and SR Legacy JSON downloads from
https://fdc.nal.usda.gov/download-datasets. Usage:

    python -I tools/build_usda_catalog.py <foundation.json> <sr_legacy.json> Infrastructure/Resources/usda-foods.json.gz

It keeps every Foundation food, plus the SR Legacy foods that are cooking ingredients: raw meat and fish cuts,
vegetables, fruit, grains, legumes, dairy, eggs, nuts, oils, spices, baking basics and so on; no baby food, fast food,
restaurant meals or salted variants. The output has the same shape as the FoodData Central API (search nutrients,
detail portions), so the app maps it with the same code as live results. Only the nutrients the app uses are kept.
"""
import gzip
import json
import re
import sys


def load(p):
    d = json.load(open(p, encoding='utf-8'))
    return d[list(d.keys())[0]]

def cat(f): return (f.get('foodCategory') or {}).get('description') or ''

def energy(f):
    by = {}
    for n in f['foodNutrients']:
        num = (n.get('nutrient') or {}).get('number'); amt = n.get('amount')
        if num and amt is not None and num not in by: by[num] = amt
    for k in ('208', '958', '957'):
        if k in by: return by[k]
    if '268' in by: return by['268'] / 4.184
    return None

# Not ingredients, or salted variants of a plain food that is kept ("without salt added" stays).
ALWAYS_OUT = re.compile(r'\b(babyfood|baby food|infant formula|with salt|(?<!without )salt added|restaurant|fast food|school lunch|usda commodity|nfs|imitation|reduced sodium|low sodium)\b', re.I)

SR_CATS = {
    'Vegetables and Vegetable Products', 'Fruits and Fruit Juices', 'Dairy and Egg Products', 'Legumes and Legume Products',
    'Cereal Grains and Pasta', 'Nut and Seed Products', 'Spices and Herbs', 'Fats and Oils', 'Finfish and Shellfish Products',
    'Poultry Products', 'Beef Products', 'Pork Products', 'Lamb, Veal, and Game Products', 'Sweets', 'Baked Products', 'Beverages',
    'Soups, Sauces, and Gravies', 'Sausages and Luncheon Meats', 'Breakfast Cereals', 'Snacks',
}

def keep_sr(f):
    d = f['description']; c = cat(f); low = d.lower()
    if c not in SR_CATS or ALWAYS_OUT.search(d): return False
    if c in ('Beef Products', 'Pork Products', 'Lamb, Veal, and Game Products', 'Poultry Products'):
        # Basic raw cuts only: no grades, trim levels or lean/fat splits.
        if 'raw' not in low: return False
        if re.search(r'separable lean only|separable fat|choice|select|prime|composite|imported|new zealand|australian|variety meats|by-products|with added solution|mechanically deboned|enhanced|retail cuts|trimmed to 1/4', low): return False
        if c == 'Lamb, Veal, and Game Products' and not re.search(r'^(lamb|veal|game meat, (deer|venison|rabbit|duck|goose|bison|elk)|game meat, bison)', low): return False
        return True
    if c == 'Spices and Herbs':
        return True
    if c == 'Finfish and Shellfish Products':
        return 'raw' in low or 'canned' in low
    if c == 'Vegetables and Vegetable Products':
        return bool(re.search(r'\braw\b|frozen, unprepared|canned, (regular pack, )?(solids and liquids|drained solids)|\bdried\b|paste|puree|sauce', low)) and 'cooked' not in low
    if c == 'Fruits and Fruit Juices':
        return bool(re.search(r'\braw\b|frozen, unsweetened|dried|canned, (water|juice) pack|juice, (raw|canned)', low)) and 'cooked' not in low
    if c == 'Legumes and Legume Products':
        return bool(re.search(r'mature seeds, (raw|canned)|\braw\b|tofu|tempeh|miso|soymilk|hummus|peanut butter|peanuts, all types, raw|flour|lentils, (raw|pink)', low))
    if c == 'Cereal Grains and Pasta':
        return not re.search(r'enriched, cooked|cooked, enriched|with added', low)
    if c == 'Dairy and Egg Products':
        return not re.search(r'dessert topping|eggnog|substitute|sour dressing|cheese food|cheese spread|pasteurized process|instant breakfast|with vegetables|lactose reduced|fortified with|without added vitamin|dry, (with|without) added|cheese sauce|prepared from recipe|stabilized', low)
    if c == 'Nut and Seed Products':
        return not re.search(r'with salt|honey roasted|chocolate', low)
    if c == 'Fats and Oils':
        return bool(re.search(r'^oil, |^butter|^lard|^shortening|^margarine|^fat, |ghee|^salad dressing, (mayonnaise|french|italian|ranch|caesar|blue)', low)) and 'industrial' not in low
    if c == 'Sweets':
        return bool(re.search(r'^(sugars?|honey|syrups?|molasses|cocoa|chocolate, (dark|baking|semisweet|milk)|baking chocolate|jams|jellies|marmalade|maple|agave|gelatin)', low)) and 'candies' not in low
    if c == 'Baked Products':
        return bool(re.search(r'^bread, (white|whole-wheat|wheat|rye|pumpernickel|multi-grain|french|italian|pita|oat|naan|cornbread)|^tortillas|^bagels, plain|^english muffins, plain|^croissants, butter|^crackers, (saltines|whole-wheat)|^rolls, (dinner|hamburger)|^pie crust|^bread crumbs|^phyllo|^puff pastry|^leavening|^baking powder|^yeast', low)) and 'toasted' not in low and 'reduced' not in low
    if c == 'Beverages':
        return bool(re.search(r'^(coffee, brewed|tea, (brewed|black|green)|beverages, (almond milk|rice milk|coconut milk|oat milk|soy milk)|alcoholic beverage, (wine, table|beer, regular|distilled)|water|orange juice|apple juice|beverages, coffee, brewed|beverages, tea)', low))
    if c == 'Soups, Sauces, and Gravies':
        return bool(re.search(r'^(soup, (stock|broth)|sauce, (pesto|tomato|soy|worcestershire|fish|hoisin|oyster|barbecue|teriyaki|hot chile|salsa|pasta)|soy sauce|fish sauce|worcestershire|vinegar)', low))
    if c == 'Sausages and Luncheon Meats':
        return bool(re.search(r'^(bacon|ham|salami|pepperoni|chorizo|bologna|frankfurter|sausage, (italian|pork|turkey|chicken)|pork sausage|turkey sausage|prosciutto|pastrami|chicken breast, deli|turkey breast)', low))
    if c == 'Breakfast Cereals':
        return bool(re.search(r'oats, regular|oat bran|muesli|granola|cream of wheat|farina|wheat germ', low)) and 'prepared with' not in low
    if c == 'Snacks':
        return bool(re.search(r'^(popcorn, air-popped|rice cakes|pretzels, hard, plain|tortilla chips, plain|potato chips, plain)', low))
    return False

def keep_fnd(f):
    return cat(f) != 'Restaurant Foods' and not ALWAYS_OUT.search(f['description'])


# Energy, macros, sugars, fiber, sodium, and the micronutrients the app tracks.
NUTRIENTS = {
    '208', '958', '957', '268', '203', '204', '205', '269', '269.3', '291', '293', '307',
    '320', '401', '328', '323', '430', '404', '405', '406', '415', '435', '418', '301', '303', '304', '309', '306', '305', '317', '312',
}


def compact(f):
    nutrients = []
    seen = set()
    for n in f['foodNutrients']:
        nutrient = n.get('nutrient') or {}
        number, amount = nutrient.get('number'), n.get('amount')
        if number in NUTRIENTS and amount is not None and amount >= 0 and number not in seen:
            seen.add(number)
            nutrients.append({'nutrientNumber': number, 'unitName': nutrient.get('unitName'), 'value': round(amount, 4)})
    portions = []
    for p in f.get('foodPortions') or []:
        if not p.get('gramWeight'):
            continue
        portion = {
            'amount': p.get('amount') or p.get('value') or 1,
            'gramWeight': p['gramWeight'],
            'sequenceNumber': p.get('sequenceNumber'),
            'measureUnit': {'name': (p.get('measureUnit') or {}).get('name')},
        }
        if p.get('modifier'):
            portion['modifier'] = p['modifier']
        if p.get('portionDescription'):
            portion['portionDescription'] = p['portionDescription']
        portions.append(portion)
    return {
        'fdcId': f['fdcId'],
        'description': f['description'].strip(),
        'foodCategory': cat(f),
        'foodNutrients': nutrients,
        'foodPortions': portions,
    }


def main(fnd_path, sr_path, out_path):
    fnd = [f for f in load(fnd_path) if keep_fnd(f) and energy(f) is not None]
    sr = [f for f in load(sr_path) if keep_sr(f) and energy(f) is not None]
    foods = sorted((compact(f) for f in fnd + sr), key=lambda x: x['fdcId'])
    with gzip.open(out_path, 'wt', encoding='utf-8', compresslevel=9) as out:
        json.dump(foods, out, ensure_ascii=False, separators=(',', ':'))
    print(f'{len(fnd)} Foundation + {len(sr)} SR Legacy = {len(foods)} foods -> {out_path}')


if __name__ == '__main__':
    main(*sys.argv[1:4])
