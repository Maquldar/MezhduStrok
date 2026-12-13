# Разбирает распознанные страницы: где какая задача и что стоит в ключе ответов.
# Ничего из книги в репозиторий не попадает: всё пишется в ~/MezhduStrokBook.
import collections, re, sys

tsv, out = sys.argv[1], sys.argv[2]
pages = collections.defaultdict(list)
for line in open(tsv, encoding="utf-8"):
    p, x, y, w, h, t = line.rstrip("\n").split("\t", 5)
    pages[int(p)].append((float(x), float(y), float(w), float(h), t))

START = {1: 21, 2: 48, 3: 68, 4: 98, 5: 116, 6: 141, 7: 167, 8: 193, 9: 220}   # «Questions and Problems»
NUM = re.compile(r"^(\d{1,3})\s?[.,](?!\d)\s*")
problems, regions = {}, []
for ch, first in START.items():
    last = 0
    for page in range(first, first + 12):
        found = 0
        lines = pages.get(page, [])
        for left, right in ((0.0, 0.5), (0.5, 1.0)):
            col = sorted([l for l in lines if left <= l[0] < right and 0.085 < l[1] < 0.75], key=lambda l: l[1])
            starts = []
            for l in col:
                m = NUM.match(l[4])
                edge = 0.15 <= l[0] < 0.235 if left == 0 else 0.515 <= l[0] < 0.6
                if m and edge and last < int(m.group(1)) <= last + (8 if last else 12):
                    last = int(m.group(1))
                    starts.append((last, l))
                    found += 1
            for i, (n, l) in enumerate(starts):
                top = l[1] - 0.008
                end = starts[i + 1][1][1] - 0.008 if i + 1 < len(starts) else max(x[1] + x[3] for x in col) + 0.012
                x0 = l[0] - 0.015
                x1 = 0.515 if left == 0 else 0.9
                body = [x[4] for x in col if top <= x[1] < end and not re.match(r"^\d\.\d [A-Z]", x[4])]
                problems[f"{ch}.{n}"] = [page, " ".join(body)]
                regions.append(f"{ch}.{n}\t{page}\t{x0:.4f}\t{top:.4f}\t{x1 - x0:.4f}\t{min(end, 0.76) - top:.4f}")
        if page > first and not found:
            break

# Ключ ответов: три колонки, порядок чтения — страница, колонка, сверху вниз.
answers, chapter, current = {}, 1, None
for page in range(227, 231):
    lines = pages.get(page, [])
    for left, right in ((0.0, 0.38), (0.38, 0.62), (0.62, 1.0)):
        col = sorted([l for l in lines if left <= l[0] < right and 0.08 < l[1] < 0.66], key=lambda l: (round(l[1], 2), l[0]))
        for *_, t in col:
            head = re.match(r"^Chapter\s*(\d)", t)
            if head:
                chapter, current = int(head.group(1)), None
                continue
            m = NUM.match(t)
            if m:
                current = f"{chapter}.{int(m.group(1))}"
                answers[current] = t[m.end():].strip()
            elif current and not re.match(r"^(Chapter|Answer|The |Motion|Units|Work|Momentum|Torque|Uniform|Simple|and |Mechanical)", t):
                answers[current] = (answers[current] + " " + t).strip()

clean = lambda s: s.replace("\t", " ").replace("\n", " ")
with open(out + "/problems.tsv", "w", encoding="utf-8") as f:
    for key, (page, text) in problems.items():
        f.write(f"{key}\t{page - 1}\t{clean(answers.get(key, ''))}\t{clean(text)}\n")
open(out + "/regions.tsv", "w").write("\n".join(regions) + "\n")
count = collections.Counter(k.split(".")[0] for k in problems)
print("задач:", len(problems), "с ответом в ключе:", sum(1 for k in problems if answers.get(k)), "по главам:", dict(count))
