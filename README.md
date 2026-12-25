# Article Graph Analysis

[![Build](https://github.com/ceylintacr/article-graph-analysis/actions/workflows/build.yml/badge.svg)](https://github.com/ceylintacr/article-graph-analysis/actions/workflows/build.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-3E78B2)
![WPF](https://img.shields.io/badge/UI-WPF-B84A6B)

**English** · [Türkçe](README.tr.md)

Draws who cites whom among scientific articles as a timeline, and finds the ones that hold the network together. The graph algorithms, the map layout and the JSON parser are written from scratch in C#.

<p align="center"><img src="docs/demo.gif" alt="Choosing an article, exploring from it step by step, then looking at betweenness and the k-core" width="860"></p>
<p align="center"><sub>Choosing an article, growing the map from it, then the strongest bridges and the most tightly linked group.</sub></p>

## What it does

- Places every article under its year, so citations run back in time.
- Finds articles by title, author or ID.
- **Explore** starts from one article and adds the h-core of each one you click.
- **Betweenness** shows which articles link parts of the network.
- **k-core** shows groups in which everyone is linked to at least k others.
- Works in Turkish and English.

Drag to move the map and use the wheel to zoom.

## Run

You need Windows and the .NET 10 SDK.

```bat
dotnet run --project src/ArticleGraph.App
```

To run the tests:

```bat
dotnet run --project tests/ArticleGraph.Tests
```

## The measures

| Measure | Meaning here |
|---|---|
| h-index | The largest h for which h of the articles citing this one have at least h citations themselves |
| h-core | Those h articles |
| h-median | The median citation count inside the h-core |
| Betweenness | How many shortest paths between other articles pass through this one, found with Brandes' algorithm |
| k-core | What is left after repeatedly removing articles that have fewer than k links |

Betweenness and k-core ignore the direction of citations and look only at the articles on the map.

## Data

The app opens with 1,000 real computer vision articles from [OpenAlex](https://openalex.org), whose data is free to use (CC0). `data/small.json` is a made-up list of 12, handy for trying your own changes.

Your own file should be a list like this. Only `id` is required.

```json
[
  {
    "id": "W2",
    "title": "A later article",
    "year": 2020,
    "authors": ["Ada Lovelace"],
    "venue": "A journal",
    "referenced_works": ["W1"]
  }
]
```

## How it is put together

```
├── src/
│   ├── ArticleGraph.Core/   JSON parser, graph, measures, map layout
│   └── ArticleGraph.App/    the window
├── tests/
├── data/
└── ArticleGraph.slnx        opens everything in Visual Studio
```

## License

[MIT](LICENSE)
