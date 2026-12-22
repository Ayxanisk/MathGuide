# Adding content

All content is JSON in `MathGuide/Resources/Raw/content`. You do not need to change any code.

- `index.json`: sections, the list of grade files, PDFs and exam formats
- `grade-01.json` … `grade-11.json`: topics, theory and problems

After every change, run `dotnet test MathGuide.Tests --filter ContentTests`.
It reports misspelt fields, missing answers, repeated ids, unclosed formulas and missing PDFs.

## What still needs to be done by people

1. **Check and complete the topic list against the curriculum.** This is a starter set, not the whole programme.
   - Grades 10–11 were chosen with the approved [grade 10–11 programme](https://edu.gov.az/uploads/emre-elave/2022/238/Riyaziyyat%20.pdf),
     but do not cover all of it. For example, vectors in space and systems of equations are missing.
   - Grade 7 was compared with the grade 7 teacher's guide. Quadrilaterals, circles, symmetry and statistics are still missing,
     and congruent triangles are not in that guide's contents.
   - For grades 1–6, 8 and 9 no list by grade was found, so the placement of topics is a proposal.
2. **Have a teacher review each topic and problem**, then change its status as shown below.
3. **Add more problems.** There are about 3 per topic. A full exam test uses 25 or 30, so students soon see the same ones again.
4. **Get permission for textbook pages and DİM tasks before adding them.** They are protected by copyright.
5. **Add PDFs in Azerbaijani.** The four current PDFs are in Russian.
6. **Confirm the grade 9 exam format with DİM.** Its numbers come from a third-party site. The other two formats come from DİM documents.
   The 60-minute limit is a suggestion, because the real exam gives one shared time for all subjects.

## A topic

```json
{
  "id": "g08-pythagoras",
  "section": "geometry",
  "title": { "az": "Pifaqor teoremi", "ru": "Теорема Пифагора" },
  "summary": { "az": "Düzbucaqlı üçbucağın tərəfləri." },
  "subtopics": [
    {
      "id": "g08-pythagoras-1",
      "title": { "az": "Teorem" },
      "verification": { "status": "draft" },
      "blocks": [
        { "kind": "text", "text": "Hipotenuzun kvadratı katetlərin kvadratları cəminə bərabərdir." },
        { "kind": "formula", "text": "$$c^2 = a^2 + b^2$$" }
      ]
    }
  ],
  "documents": ["pythagoras-ru"],
  "problems": []
}
```

Text is either a plain string in Azerbaijani or an object with `az` and an optional `ru`. Without `ru`, Russian users see the Azerbaijani text.
Formulas are LaTeX between `$…$` or `$$…$$`. In JSON every `\` is written twice: `\\frac{1}{2}`. A decimal comma is `0{,}5`.
Block kinds are `text`, `formula`, `example` and `tip`.

## A problem

```json
{
  "id": "8-03-4",
  "type": "coded",
  "difficulty": "easy",
  "prompt": "Katetlər 9 sm və 12 sm-dir. Hipotenuzu tap (sm).",
  "answers": ["15"],
  "answer": "15 sm",
  "hints": ["Katetlərin kvadratlarını topla."],
  "steps": [{ "text": "$c^2 = 81 + 144 = 225$, $c = 15$ sm", "rule": "$c^2 = a^2 + b^2$" }],
  "verification": { "status": "draft" }
}
```

- `id` is the code a student types to find the problem: grade, topic number, problem number. Never reuse or change an id, because saved progress refers to it.
- `type` is one of:
  - `choice` (qapalı): add `options` and `correctOption`. The first option is 0.
  - `coded` (kodlaşdırılan): `answers` lists every accepted value. `0,5`, `0.5` and `1/2` count as equal. Separate several roots with `;`, in any order.
  - `written` (yazılı): the student compares their solution with yours.
- `difficulty` is `easy`, `medium` or `hard`.

## Status

| Status | Use it when | Also required |
| --- | --- | --- |
| `draft` | Nobody has checked it yet | |
| `reviewed` | A teacher checked the text, the answer and every step | `reviewedBy`, `reviewedOn` |
| `official` | It is copied from an official publication, with permission | `source` |

```json
"verification": { "status": "reviewed", "reviewedBy": "A. Məmmədova", "reviewedOn": "2027-01-15" }
```

Never mark generated text as `reviewed` or `official`. Students can choose to practise only with checked problems.

## A PDF

1. Put the file in `MathGuide/Resources/Raw/pdf/grade-NN/`. Use lower-case Latin letters, digits and hyphens in the name.
2. Add it to `documents` in `index.json` with an `id`, `title`, `file` and `language`.
3. Add its id to `documents` of the topic.

PDFs are part of the download. Keep each one small, and compress scans.
