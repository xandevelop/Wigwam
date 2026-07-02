# Wigwam examples

Run any of these with the `wigwam` command line tool (the `Xandevelop.Wigwam.Outputs` project):

```
# Print the plain-English narrative for business review
dotnet run --project Xandevelop.Wigwam.Outputs -- Examples/Login/LoginTests.stpp -t english

# Cross-compile to runnable test code
dotnet run --project Xandevelop.Wigwam.Outputs -- Examples/Login/LoginTests.stpp -t selenium-csharp -t playwright-typescript -o build
```

## HelloWorld/

The smallest self-contained script. Shows that *nothing* is built into the compiler:
even the `say` command is declared in the script, along with its translation to every
target language.

## StandardLibrary/

`web.stpp` is the web-testing standard library: `open`, `click`, `type`, `echo`, `pause`,
`wait for element visible`, and the `assert ...` commands - each declared with `emit`
translations for the english, selenium-csharp, playwright-typescript and selenese targets.

This file is meant to be copied and extended by users. Add commands, add targets, or write
a library for something that isn't a web browser at all - the compiler doesn't care.

Note that `assert url contains` deliberately has no selenese translation: compile
`Login/LoginTests.stpp` with `-t selenese` to see how Wigwam reports a missing translation
(a precise error pointing at the library line to extend, never a silently dropped step).

## Login/

A realistic two-layer suite:

- `LoginTests.stpp` - business-readable tests. A product owner can review coverage here.
- `LoginPage.stpp` - QA-owned implementation of each step *in the same language*, plus the
  control declarations (selectors) for the page, and pre/post conditions that let the
  compiler check at compile time that each step is used on the right page.
