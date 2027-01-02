#!/usr/bin/env python3
"""Writes the component pages of the manual (Documentation~/components/*.md) from the source.

Each page is the class's own summary, what generate_parts.py adds by hand for it (how to add it, a picture,
an example), and tables of its settings, properties, methods and events taken from the XML comments. Run it
after changing a public member, from the package folder:  python3 Documentation~/generate.py
With --check it writes nothing, and fails where a page is not what it would write: somebody changed a page by hand
(that text belongs in generate_parts.py), or a public member and not the pages.
"""
import glob
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
from generate_parts import PAGES  # noqa: E402  (name, title, files, hand-written part)

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.join(ROOT, 'Documentation~', 'components')
CHECK = '--check' in sys.argv
OTHER = []      # pages that are not what this writes


def clean(doc):
    """XML comment text as Markdown."""
    doc = re.sub(r'<see cref="([^"]+)"\s*/>', lambda m: '`' + m.group(1).split('(')[0].replace('Baked.', '') + '`', doc)
    doc = re.sub(r'<paramref name="([^"]+)"\s*/>', r'`\1`', doc)
    doc = re.sub(r'<c>(.*?)</c>', r'`\1`', doc)
    doc = re.sub(r'</?para>', '\n\n', doc)
    doc = re.sub(r'<inheritdoc\s*/>', '', doc)
    doc = re.sub(r'[ \t]*\n[ \t]*(?!\n)', ' ', doc)
    return re.sub(r' {2,}', ' ', re.sub(r'\n +', '\n', doc)).strip()


def tag(doc, name):
    m = re.search(r'<%s>(.*?)</%s>' % (name, name), doc, re.S)
    return clean(m.group(1)) if m else ''


def nicify(name):
    """A field's name as the Inspector shows it."""
    words = re.sub(r'([a-z0-9])([A-Z])', r'\1 \2', name)
    return words[:1].upper() + words[1:]


def constants(paths):
    """The numbers a class has given a name, so that a default shows the number and not the name."""
    found = {}
    for path in paths:
        for line in open(path, encoding='utf-8'):
            m = re.match(r'\s*(?:public |internal |private )?const \w+ (.+?);', line)
            if m:
                found.update(re.findall(r'(\w+) = ([^,;]+)', m.group(1)))
    return found


def constants_elsewhere():
    """The same of every class, as `Class.Name`."""
    found = {}
    for folder, _, files in os.walk(os.path.join(ROOT, 'Runtime')):
        for file in sorted(files):
            if file.endswith('.cs'):
                found.update({file.split('.')[0] + '.' + k: v for k, v in constants([os.path.join(folder, file)]).items()})
    return found


def value(text, named):
    """A default as a reader would write it."""
    text = text.strip()
    text = named.get(text, text)
    text = re.sub(r'(?<=[0-9.])f\b', '', text)
    text = re.sub(r'^new\s*\((.*)\)$', r'(\1)', text)
    text = re.sub(r'^new [A-Za-z.<>]+\s*\(\)$', '', text)
    text = text.replace('~0', 'Everything').replace('Usual()', 'tiles, plaster, brick')
    text = re.sub(r'^[A-Z]\w+\.([A-Z]\w+)$', r'\1', text)
    return text


def members(path, cls):
    """The documented public members declared in one file, in order."""
    out = []
    doc, attrs = [], []
    text = open(path, encoding='utf-8').read()
    # (A declaration over several lines is read as one.)
    text = re.sub(r'(?m)^( *public [^;{}\n]*\([^)]*\))', lambda m: re.sub(r'(?<=\()\s*\n\s*|\s*\n\s*(?=\))', '', m.group(1)).replace('\n', ' '), text)
    lines = [re.sub(r'(?<=\S) {2,}', ' ', line) if line.lstrip().startswith('public ') else line for line in text.split('\n')]
    depth, cls_depth, entered = 0, None, False
    for line in lines:
        s = line.strip()
        if cls_depth is not None and depth >= cls_depth:
            entered = True
        elif cls_depth is not None and entered:
            break
        s = re.sub(r'^(\[[^\]]*\]\s*)+(?=public )', '', s)
        if cls_depth is None and re.search(r'\b(class|struct)\s+%s\b' % re.escape(cls), s):
            cls_depth = depth + 1
        inside = cls_depth is not None and depth == cls_depth
        if s.startswith('///'):
            if inside:
                doc.append(s[3:].strip())
        elif s.startswith('[') and s.endswith(']') and inside:
            attrs.append(s)
        elif inside and s.startswith('public ') and doc:
            # (A property whose accessors begin on the next line.)
            if re.match(r'public [^;{(=]+$', s) and not re.search(r'\b(class|struct|enum|interface)\b', s):
                s += ' {'
            out.append((' '.join(doc), list(attrs), s))
            doc, attrs = [], []
        elif s and not s.startswith('//'):
            doc, attrs = [], []
        depth += line.count('{') - line.count('}')
    return out


def summary_of(path, cls):
    text = open(path, encoding='utf-8').read()
    m = re.search(r'((?:[ \t]*///.*\n)+)(?:[ \t]*\[.*\][^\n]*\n)*[ \t]*public (?:sealed |abstract |static |partial )*class %s\b' % re.escape(cls), text)
    if not m:
        return ''
    doc = '\n'.join(l.strip()[3:].strip() for l in m.group(1).strip().split('\n'))
    return tag(doc, 'summary')


def row(*cells):
    return '| ' + ' | '.join(c.replace('|', '\\|').replace('\n', ' ') for c in cells) + ' |'


def page(name, title, files, part):
    paths = []
    for pattern in files:
        paths += sorted(glob.glob(os.path.join(ROOT, pattern)), key=lambda q: (os.path.basename(q) != name + '.cs', q))
    if not paths:
        raise SystemExit('no source for ' + name)
    summary = ''
    for p in paths:
        summary = summary or summary_of(p, name)
    settings, props, methods, events = [], [], [], []
    named = {**constants_elsewhere(), **constants(paths)}
    for p in paths:
        for doc, attrs, decl in members(p, name):
            text = tag(doc, 'summary')
            if not text or 'inheritdoc' in doc and not text:
                continue
            if any('HideInInspector' in a for a in attrs):
                continue
            head = decl.split('=>')[0].split('{')[0]
            if ' event ' in decl:
                m = re.match(r'public (?:static )?event (.+?) (\w+);', decl)
                events.append((('static ' if ' static ' in decl else '') + m.group(2), m.group(1), text))
            elif '(' in head.split('=')[0]:
                m = re.match(r'public ((?:static |override |virtual )*)(.+?) (\w+)\((.*)\)', head.strip())
                if not m or 'override' in m.group(1):
                    continue
                returns = tag(doc, 'returns')
                sig = '%s%s(%s)' % ('static ' if 'static' in m.group(1) else '', m.group(3), re.sub(r'(?<== )[A-Z]\w+\.[A-Z]\w+', lambda c: named.get(c.group(0), c.group(0)), m.group(4)))
                methods.append((sig, m.group(2), text + (' Returns: ' + returns[:1].lower() + returns[1:] if returns else '')))
            elif '=>' in decl or '{' in decl.split('=')[0]:   # (a brace after = is an array's starting values)
                m = re.match(r'public ((?:static |override |virtual )*)(.+?) (\w+)\s*(?:=>|\{)', decl)
                if not m or 'override' in m.group(1):
                    continue
                props.append((('static ' if 'static' in m.group(1) else '') + m.group(3), m.group(2), text))
            else:
                m = re.match(r'public (?!const|static|readonly)(.+?) (\w+)\s*(?:=\s*(.*))?;', decl)
                if not m:
                    continue
                group = next((re.search(r'Header\("([^"]+)"\)', a).group(1) for a in attrs if 'Header(' in a), None)
                default = value(m.group(3) or '', named)
                kind = m.group(1).strip()
                if kind == 'bool':
                    default = 'on' if default == 'true' else 'off'
                elif not default and kind in ('float', 'int'):
                    default = '0'
                elif default == '()':
                    default = ''
                settings.append((group, nicify(m.group(2)), default, text))
    if not summary or not (settings or props or methods or events):
        raise SystemExit('nothing found for %s: is it still in %s?' % (name, ', '.join(files)))
    md = ['# ' + title, '', summary, '']
    if part:
        md += [part.strip(), '']
    if settings:
        md += ['## Settings', '', 'As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).', '',
               row('Setting', 'Default', 'What it does'), row('---', '---', '---')]
        for group, label, default, text in settings:
            if group:
                md.append(row('**' + group + '**', '', ''))
            md.append(row(label, '`' + default + '`' if default else '', text))
        md.append('')
    if props:
        md += ['## Properties', '', row('Property', 'Type', 'What it gives'), row('---', '---', '---')]
        md += [row('`' + n + '`', '`' + t + '`', d) for n, t, d in props] + ['']
    if methods:
        md += ['## Methods', '', row('Method', 'Returns', 'What it does'), row('---', '---', '---')]
        md += [row('`' + s + '`', '`' + r + '`', d) for s, r, d in methods] + ['']
    if events:
        md += ['## Events', '', row('Event', 'Type', 'When it is raised'), row('---', '---', '---')]
        md += [row('`' + n + '`', '`' + t + '`', d) for n, t, d in events] + ['']
    md += ['[Back to the manual](../index.md)', '']
    os.makedirs(OUT, exist_ok=True)
    at = os.path.join(OUT, name + '.md')
    if CHECK:
        if not os.path.exists(at) or open(at, encoding='utf-8').read() != '\n'.join(md):
            OTHER.append(name)
    else:
        open(at, 'w', encoding='utf-8').write('\n'.join(md))
    return len(settings), len(props), len(methods), len(events)


if __name__ == '__main__':
    for name, title, files, part in PAGES:
        counts = page(name, title, files, part)
        if not CHECK:
            print('%-22s settings %2d, properties %2d, methods %2d, events %2d' % ((name,) + counts))
    if OTHER:
        raise SystemExit('not what generate.py writes: %s' % ', '.join(OTHER))
