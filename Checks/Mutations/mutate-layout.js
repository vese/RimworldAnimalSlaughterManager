// Breaks one condition of ASM.ScrollViewLayout.GetLayout (M1–M4) or one step of the text of the limit field of the
// slaughter manager's table on purpose: M5 — SlaughterTableRow.MaxCol does not filter digits
// (DigitsOnlyTextHelper.GetDigitsOnly), M6 — the zeros in front stay (DigitsOnlyTextHelper.GetWithoutLeadingZeros),
// M7 — MaxCol skips the second step, M8 — the first step gets the buffer, not what the field returned. A harness
// that stays green on a broken build is no check. The files
// are restored by the caller. A mutation is a literal found once in its file, or a regular expression (it may then
// span lines; the tree is CRLF).
//   node mutate-layout.js <worktree> <M1..M8> | --list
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
    // The limit field takes the text of the field as it is: letters, signs and spaces stay in it.
    M5: [
        row,
        'string typed = DigitsOnlyTextHelper.GetDigitsOnly(Widgets.TextField(field, buffer ?? val.ToString()));',
        'string typed = Widgets.TextField(field, buffer ?? val.ToString());',
    ],
    // The zeros in front stay: the field keeps «05» and «007» as typed.
    M6: [
        helper,
        'return zeros == 0 ? text : text.Substring(zeros);',
        'return text;',
    ],
    // The second step is skipped: the limit field shows the digits with the zeros in front.
    M7: [
        row,
        'string s = DigitsOnlyTextHelper.GetWithoutLeadingZeros(typed);',
        'string s = typed;',
    ],
    // The first step gets the buffer, not what the field returned: what the player types does not reach the filter.
    M8: [
        row,
        'string typed = DigitsOnlyTextHelper.GetDigitsOnly(Widgets.TextField(field, buffer ?? val.ToString()));',
        'Widgets.TextField(field, buffer ?? val.ToString()); string typed = DigitsOnlyTextHelper.GetDigitsOnly(buffer ?? val.ToString());',
    ],
};

if (root && id === '--list') {
    console.log(Object.keys(mutations).join(' '));
    process.exit(0);
}

if (!root || !mutations[id]) {
    console.error('usage: node mutate-layout.js <worktree> <M1..M8> | --list');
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
