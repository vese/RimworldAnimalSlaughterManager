// Breaks one condition of ASM.ScrollViewLayout.GetLayout (M1–M4) or one line of the limit column of the slaughter
// manager's table on purpose: M5 — the column's lower bound is gone and an emptied field is no longer 0,
// M6 — the zeros in front stay (DigitsOnlyTextHelper.GetWithoutLeadingZeros), M7 — the field's number never applies,
// M8 — the buffer keeps the text typed before, M9 — the column's top bound is not the top of the type, M10 — «∞» does
// not take the current number, M11 — «✕» does not lift the limit, M12 — the same value notifies like a change. A
// harness that stays green on a broken build is no check. The files
// are restored by the caller. A mutation is a literal found once in its file, or a regular expression (it may then
// span lines; the tree is CRLF).
//   node mutate-layout.js <worktree> <M1..M12> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const layout = 'Source/AnimalSlaughterManager/Ui/ScrollViewLayout.cs';
const row = 'Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/Elements/SlaughterTableRow.cs';
const helper = 'Source/AnimalSlaughterManager/Ui/DigitsOnlyTextHelper.cs';

const mutations = {
    M1: [
        layout,
        'bool vertical = contentHeight - bottomPad > outRect.height',
        'bool vertical = contentHeight > outRect.height',
    ],
    M2: [
        layout,
        'float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;',
        'float viewHeight = Mathf.Max(contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f), outRect.height);',
    ],
    M3: [
        layout,
        'float viewHeight = vertical ? contentHeight + (horizontal ? UIConstants.ScrollbarWidth : 0f) : outRect.height;',
        'float viewHeight = vertical ? contentHeight : outRect.height;',
    ],
    M4: [
        layout,
        'horizontal |= vertical && tableWidth > outRect.width - UIConstants.ScrollbarWidth;',
        'horizontal |= false;',
    ],
    // The column's lower bound is gone: an emptied field is no longer 0.
    M5: [
        row,
        'NumericFieldHelper.Draw(field, val, MinLimit, MaxLimit)',
        'NumericFieldHelper.Draw(field, val, int.MinValue, MaxLimit)',
    ],
    // The zeros in front stay: the field keeps «05» and «007» as typed.
    M6: [
        helper,
        'return zeros == 0 ? text : text.Substring(zeros);',
        'return text;',
    ],
    // The field's number never applies: the limit keeps its former value.
    M7: [
        row,
        'if (taken != val)',
        'if (false)',
    ],
    // The buffer keeps the text typed before: the shown limit is not stored.
    M8: [
        row,
        'buffer = val.ToString();',
        'buffer = buffer;',
    ],
    // The column's top bound is not the top of the type: a number beyond it is clamped to a billion.
    M9: [
        row,
        'NumericFieldHelper.Draw(field, val, MinLimit, MaxLimit)',
        'NumericFieldHelper.Draw(field, val, MinLimit, 1000000000)',
    ],
    // «∞» does not take the current number: the limit becomes 0.
    M10: [
        row,
        'val = current;',
        'val = 0;',
    ],
    // «✕» does not lift the limit: it becomes 0 instead of «∞».
    M11: [
        row,
        'val = -1;',
        'val = 0;',
    ],
    // The same value notifies like a change.
    M12: [
        row,
        'if (taken != val)',
        'if (taken != current)',
    ],
};

if (root && id === '--list') {
    console.log(Object.keys(mutations).join(' '));
    process.exit(0);
}

if (!root || !mutations[id]) {
    console.error('usage: node mutate-layout.js <worktree> <M1..M12> | --list');
    process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = from instanceof RegExp ? text.match(from)?.[0] : text.split(from).length - 1 === 1 ? from : null;

if (!found) {
    console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
    process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ')}`);
