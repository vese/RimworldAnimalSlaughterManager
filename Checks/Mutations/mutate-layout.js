// Breaks one condition of Dialog_TraitTable.GetScrollLayout on purpose: a layout harness that stays green on a
// broken build is no check. The original file is restored by the caller.
//   node mutate-layout.js <Dialog_TraitTable.cs> <M1|M2|M3|M4>
const fs = require('fs');

const [file, id] = process.argv.slice(2);
// Each mutation lists its spellings: the trait table's own method (BottomPad) and the shared helper (bottomPad).
const mutations = {
    M1: [
        ['bool vertical = contentHeight - BottomPad > outRect.height', 'bool vertical = contentHeight > outRect.height'],
        ['bool vertical = contentHeight - bottomPad > outRect.height', 'bool vertical = contentHeight > outRect.height'],
    ],
    M2: [
        ['float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;', 'float viewHeight = Mathf.Max(contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f), outRect.height);'],
    ],
    M3: [
        ['float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;', 'float viewHeight = vertical ? contentHeight : outRect.height;'],
    ],
    M4: [
        ['horizontal |= vertical && tableWidth > outRect.width - UIConstants.ScrollbarWidth;', 'horizontal |= false;'],
    ],
};

if (!file || !mutations[id]) {
    console.error('usage: node mutate-layout.js <Dialog_TraitTable.cs | ScrollViewLayout.cs> <M1|M2|M3|M4>');
    process.exit(2);
}

const source = fs.readFileSync(file, 'utf8');
const spelling = mutations[id].find(([from]) => source.includes(from));

if (!spelling) {
    console.error(`${id}: the line to break is not found`);
    process.exit(1);
}

const [from, to] = spelling;
const count = source.split(from).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times, expected once`);
    process.exit(1);
}

fs.writeFileSync(file, source.replace(from, to));
console.log(`${id}: ${from.trim()}\n -> ${to.trim()}`);
