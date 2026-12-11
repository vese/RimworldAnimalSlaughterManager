// Breaks one condition of ASM.ScrollViewLayout.GetLayout on purpose: a layout harness that stays green on a broken
// build is no check. The original file is restored by the caller.
//   node mutate-layout.js <ScrollViewLayout.cs> <M1|M2|M3|M4>
const fs = require('fs');

const [file, id] = process.argv.slice(2);
const mutations = {
    M1: [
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
    console.error('usage: node mutate-layout.js <ScrollViewLayout.cs> <M1|M2|M3|M4>');
    process.exit(2);
}

const source = fs.readFileSync(file, 'utf8');
const [[from, to]] = mutations[id];
const count = source.split(from).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times, expected once`);
    process.exit(1);
}

fs.writeFileSync(file, source.replace(from, () => to));
console.log(`${id}: ${from.trim()}\n -> ${to.trim()}`);
