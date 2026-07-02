# Wigwam

Wigwam is a plain-English testing language that cross-compiles to real test frameworks.

- **Business users** read the tests for coverage - no code knowledge needed.
- **QA** implement the steps in the *same* language (not C#, not TypeScript, not Gherkin step
  definitions) using simple pipe-separated commands like `click | ${Log In Button}`.
- **The compiler** cross-compiles the whole suite to C# + Selenium, TypeScript + Playwright,
  a plain-English narrative, or a Selenium IDE `.side` file - and new targets can be added
  without touching your tests, so your test suite survives whatever framework comes next.

Crucially, **no command is hard-coded in the compiler**. Commands like `click`, `type` and
`open` are declared in standard libraries written in Wigwam itself, together with how each
command translates ("emits") into every target language. Change the library and you can target
new frameworks - or things that aren't web browsers at all.

## A taste

`LoginTests.stpp` - the layer a product owner reviews:

```
include | LoginPage.stpp

test | I can log on with correct credentials
	open the login page
	input username and password | Username = bob@example.com | Password = alligator1
	click the log in button
	check that I am on the home page
```

`LoginPage.stpp` - the layer QA writes, in the same language:

```
include | ../StandardLibrary/web.stpp

func | input username and password | Username | Password
	pre | Current Page | Login
	type | ${Username Box} | ${Username}
	type | ${Password Box} | ${Password}

control | Username Box | id = username | friendly name = the username box
control | Password Box | id = password | friendly name = the password box
```

`web.stpp` - the standard library that defines the commands *and* their translations:

```
command | type | target | value          # Type a value into a control
	emit | english | Type {value} into {target}
	emit | selenium-csharp | Driver.FindElement({target}).SendKeys({value});
	emit | playwright-typescript | await page.locator({target}).fill({value});
	emit | selenese | type | {target} | {value}
```

Compile it:

```
dotnet run --project Xandevelop.Wigwam.Outputs -- Examples/Login/LoginTests.stpp -t english
dotnet run --project Xandevelop.Wigwam.Outputs -- Examples/Login/LoginTests.stpp -t selenium-csharp -t playwright-typescript -o build
```

English output (for review):

```
Test: I can log on with correct credentials
    open the login page
        Open the browser at "https://www.example.com/login"
    input username and password (Username: bob@example.com, Password: alligator1)
        Type "bob@example.com" into the username box
        Type "alligator1" into the password box
    ...
```

C# + Selenium output (for running):

```csharp
[Test]
public void ICanLogOnWithCorrectCredentials()
{
    // open the login page
    Driver.Navigate().GoToUrl("https://www.example.com/login");
    // input username and password (Username: bob@example.com, Password: alligator1)
    Driver.FindElement(By.Id("username")).SendKeys("bob@example.com");
    ...
}
```

See [Examples/](Examples/) for complete, runnable examples.

## Language reference

Wigwam is line-based. Fields are separated by `|`. `#` starts a comment (use `\#` for a
literal hash). Indentation is optional but encouraged.

| Construct | Syntax |
|---|---|
| Comment | `# anything` (also allowed at the end of a line) |
| Include | `include \| relative/path.stpp` |
| Test | `test \| name` - statements follow until the next declaration |
| Function | `func \| name { \| parameter[=default] }` |
| Call / command use | `name { \| argument }` - arguments positional or named (`Username = bob`) |
| Command definition | `command \| name { \| parameter[=default] }` |
| Translation | `emit \| target \| template` - attached to the command definition above it |
| Control | `control \| name \| id=... / css=... / xpath=... \| friendly name = ...` |
| Pre condition | `pre \| variable \| value [\| comparison]` - inside a function |
| Post condition | `post \| variable \| value` - inside a function |

**Variables**: `${name}` refers to a function parameter, or - if no parameter matches - a
declared control. Controls render per target: `By.Id("username")` in C#, `#username` in
Playwright, `id=username` in selenese, and their friendly name in English.

**Emit templates**: `{param}` renders the argument in the target's default style (quoted
string literal in code targets, selectors for controls); `{param:raw}` renders it verbatim
(numbers, code); `{param:literal}` forces a string literal; `{{` and `}}` are literal braces.
Templates may contain `|` (useful for selenese, which is itself pipe-separated).

**Pre/post conditions** describe the state a function needs and leaves behind (e.g. which
page you're on). The compiler tracks them through each test at *compile time*: calling
`click the log in button` before `open the login page` is a compile error, and overloaded
functions (same name, different preconditions) are resolved automatically.

If a command has no `emit` for the target you're compiling to, you get a precise error
telling you which library file and line to extend - tests never silently lose steps.

## Output targets

| Target name | Output | Notes |
|---|---|---|
| `english` | Plain-English narrative | For business review of coverage |
| `selenium-csharp` | NUnit + Selenium WebDriver C# file | Needs NUnit, Selenium.WebDriver, Selenium.Support packages |
| `playwright-typescript` | Playwright `.spec.ts` file | Runs with `npx playwright test` |
| `selenese` | Selenium IDE `.side` project | Runs with `selenium-side-runner` |

Targets are small classes (see `Xandevelop.Wigwam.OutputTargets`) that provide the file
skeleton and value/selector formatting. All command semantics come from the libraries'
`emit` templates, so adding a target usually means ~100 lines of C# plus one `emit` line per
command in your library - and because libraries are user-editable, targets don't have to be
web browsers.

## Solution layout

| Project | Purpose |
|---|---|
| `Xandevelop.Wigwam.Compiler` | The language compiler (source → AST + compile messages) |
| `Xandevelop.Wigwam.OutputTargets` | Cross-compilation targets (English, C#+Selenium, TS+Playwright, SIDE) |
| `Xandevelop.Wigwam.Outputs` | The `wigwam` command line tool |
| `Xandevelop.Wigwam.Fiddle` | Blazor WebAssembly playground with live output tabs |
| `Xandevelop.Wigwam.TestConsole` | Scratch console for compiler development |
| `XanDevelop.Wigwam.Tests` | Unit + integration tests (`dotnet test`) |
| `Examples` | Standard library and example test suites |

## Building

```
dotnet build Xandevelop.Wigwam.sln
dotnet test XanDevelop.Wigwam.Tests
dotnet run --project Xandevelop.Wigwam.Outputs -- Examples/HelloWorld/HelloWorld.stpp -t english
```

## Status / roadmap

Working today: the compiler (tests, functions, parameters, pre/post conditions with
compile-time checking and overload resolution, controls, includes, user-defined commands with
per-target translations) and four output targets.

Planned:
- URL declarations (`url | name | address`) and richer variable handling at runtime
- More standard library commands (select, hover, frames, cookies, ...)
- More targets (Python + Playwright, Appium for mobile, API testing plugins)
- IDE support for scripts
