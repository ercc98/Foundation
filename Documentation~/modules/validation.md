# Validation

Finds duplicate ids before they cause problems in the game.

## In the Editor

- **ErccDev > Foundation > Validate Catalogs and Achievements** checks every collection catalog and achievement in the project and reports to the console.
- **ErccDev > Audio > Validate Sound Groups** does the same for the [sound groups](audio.md#editor-tools), and also finds missing clips.
- Catalogs and achievement managers also warn about duplicates when you edit them.

## In your own code

`IdValidator` works with any list of ids. Namespace: `ErccDev.Foundation.Core.Validation`.

```csharp
foreach (var id in IdValidator.FindDuplicates(new[] { "sword", "shield", "sword" }))
    Debug.LogWarning($"Duplicate id: {id}");
```

## Limits

Null and empty ids are ignored, so an achievement or entry without an id is not reported.
