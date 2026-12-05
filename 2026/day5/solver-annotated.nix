# This is an AI-generated nix-translation of my original Solver.cs
# Its purpose is to learn the Nix language.
# See ./solver.nix for a version of this file without comments.

# =============================================================================
# Day 5 solver, written in the Nix language.
#
# Run it from this directory with:
#     nix eval --raw -f solver.nix
#
# A FEW THINGS TO KNOW ABOUT NIX BEFORE READING:
#
# * Nix is a *functional*, *expression-based* language. There are no
#   statements, no variables you can change, and no loops. A Nix file is ONE
#   expression that evaluates to ONE value. This whole file evaluates to a
#   single string: "A: ...\nB: ...\n".
#
# * Instead of loops we use recursion (a function calling itself) and list
#   functions such as `map`, `filter` and `foldl'`.
#
# * Nix is *lazy*: a value is only computed when something actually needs it.
#
# * Lines starting with `#` are comments. (`/* ... */` also works.)
#
# * Function calls use spaces, not parentheses or commas:
#       C#:   f(x, y)
#       Nix:  f x y
#   Parentheses are only used for grouping, e.g. `f (g x)` means "call g with
#   x, then call f with the result". Without them, `f g x` would pass `g` and
#   `x` as two separate arguments to `f`.
#
# * Spaces around operators matter more than in most languages:
#   `a-b` is a single identifier (names may contain `-` and `'`), and
#   `a/b` is a file path! Always write `a - b` and `a / b`.
#
# * `builtins` is an attribute set (think: object/dictionary) holding all the
#   functions that come with Nix, e.g. `builtins.readFile`. A few of them,
#   like `map` and `toString`, can also be used without the `builtins.` prefix.
# =============================================================================

# `let ... in <expression>` defines local names (bindings), which can then be
# used in the expression after `in`. Each binding is `name = value;` (note the
# semicolon). The order of the bindings doesn't matter, and they can refer to
# each other, because of laziness.
let
  # ---------------------------------------------------------------------------
  # PARSING THE INPUT
  # ---------------------------------------------------------------------------

  # `./input.txt` (no quotes) is a *path literal*, relative to this file.
  # `builtins.readFile` returns the file's contents as a string.
  #
  # `builtins.split regex string` splits a string, but it returns the pieces
  # with lists of regex capture groups in between them:
  #     builtins.split "\n" "foo\nbar"   ==>   [ "foo" [ ] "bar" ]
  # (Lists in Nix are written `[ a b c ]`: separated by spaces, no commas.)
  #
  # `builtins.head` returns the first element of a list, so this gives us the
  # first line of the input, e.g. "[*7] [*8] [bksp] [0->1] ...".
  firstLine = builtins.head (builtins.split "\n" (builtins.readFile ./input.txt));

  # `s: <body>` is an anonymous function (lambda) taking one argument `s`.
  # In C# this would be `s => <body>`.
  #
  # `builtins.filter f list` keeps the elements of `list` for which `f`
  # returns true. Here we keep only the real strings (dropping the `[ ]`
  # capture-group lists that `split` put between them) and skip empty ones.
  #
  # Result: [ "[*7]" "[*8]" "[bksp]" "[0->1]" ... ]
  buttonStrings = builtins.filter (s: builtins.isString s && s != "") (builtins.split " " firstLine);

  # ---------------------------------------------------------------------------
  # SMALL HELPER FUNCTIONS
  # ---------------------------------------------------------------------------

  # Converts a string of digits to an integer: "0042" -> 42
  #
  # Nix has no built-in "parse int" function, but a string like "42" is valid
  # JSON for the number 42, so `builtins.fromJSON` does the conversion.
  # JSON doesn't allow leading zeros though ("042" is an error), so we strip
  # them first with a regex.
  #
  # `builtins.match regex string` returns a list of the capture groups if the
  # WHOLE string matches, or `null` if it doesn't:
  #     builtins.match "0*([0-9]+)" "0042"   ==>   [ "42" ]
  toInt = s: builtins.fromJSON (builtins.head (builtins.match "0*([0-9]+)" s));

  # Converts an integer to its octal (base 8) representation as a string:
  # 10 -> "12"
  #
  # `if cond then a else b` is an *expression* that returns a value (like
  # C#'s `cond ? a : b`). Because it must always return something, the
  # `else` is required.
  #
  # This function is *recursive*: it calls itself with a smaller number.
  # `/` on integers is integer division (it rounds down for positive numbers).
  # Nix has no `%` (modulo) operator, so the last octal digit, n % 8, is
  # written as `n - n / 8 * 8`.
  # `+` on two strings concatenates them, and `toString` turns the integers
  # into strings.
  toOct = n: if n < 8 then toString n else toOct (n / 8) + toString (n - n / 8 * 8);

  # A function that takes TWO arguments: `s: i: ...`.
  # In Nix every function really takes exactly one argument. `s: i: body` is a
  # function that takes `s` and returns *another* function, which takes `i`.
  # Calling it looks the same as calling a two-argument function:
  # `char "abc" 1` ==> "b".
  #
  # `builtins.substring start length string` returns part of a string.
  char = s: i: builtins.substring i 1 s;

  # ---------------------------------------------------------------------------
  # THE BUTTONS
  # ---------------------------------------------------------------------------

  # Turns a button string like "[*7]" into a FUNCTION that takes the current
  # display value (a string) and returns the new display value (a string).
  #
  # Functions are ordinary values in Nix, so we can return them, keep them in
  # lists, and so on. This replaces the C# `Button` class and its `Operator`
  # enum: each button simply *is* its `ApplyOperator` function.
  #
  # The function is written over several lines here, but `raw: let ... in ...`
  # is still just "a function of `raw` whose body is a let-expression".
  parseButton =
    raw:
    let
      # Strip the brackets: "[*7]" -> "*7"
      s = builtins.substring 1 (builtins.stringLength raw - 2) raw;
      # The first character, e.g. "*"
      op = char s 0;
      # The second character as a number, e.g. 7.
      # (Because of laziness this is only computed for buttons that use it.
      # For "bksp", toInt "k" would fail, but it is never evaluated.)
      arg = toInt (char s 1);
      len = builtins.stringLength s;
    in
    # A chain of if / else if / else that returns the right function.
    # Each `(d: ...)` is a lambda taking the current display value `d`.
    if len == 1 then
      # Digit button, e.g. "8": append the digit, replacing a lone "0"
      (d: if d == "0" then s else d + s)
    else if op == "*" then
      # Multiply button, e.g. "*7"
      (d: toString (toInt d * arg))
    else if op == "/" then
      # Divide button, e.g. "/2" (integer division)
      (d: toString (toInt d / arg))
    else if s == "oct" then
      # Show the number in octal
      (d: toOct (toInt d))
    else if s == "bksp" then
      # Backspace: remove the last character, or show "0" if only one is left
      (
        d: if builtins.stringLength d > 1 then builtins.substring 0 (builtins.stringLength d - 1) d else "0"
      )
    else
      # Replace button, e.g. "0->1": replace every "0" with "1".
      # `builtins.replaceStrings [ from ... ] [ to ... ] string`
      # The parentheses around `(char s 0)` are needed: without them the list
      # `[ char s 0 ]` would contain three elements: `char`, `s` and `0`.
      (d: builtins.replaceStrings [ (char s 0) ] [ (char s 3) ] d);

  # Presses a button on display value `d`.
  # If the result has more than 4 characters it doesn't fit on the display,
  # so nothing happens and the display keeps showing `d`.
  press =
    button: d:
    let
      r = button d;
    in
    if builtins.stringLength r > 4 then d else r;

  # `map f list` applies `f` to every element (like LINQ's `Select`).
  # This gives us a list of button functions.
  buttons = map parseButton buttonStrings;

  # ---------------------------------------------------------------------------
  # LIST HELPERS
  # ---------------------------------------------------------------------------

  # Given a list of display values, returns every value you can get by
  # pressing ONE more button on any of them.
  #
  # `builtins.concatMap f list` is `map` followed by flattening the resulting
  # list of lists into one list (like LINQ's `SelectMany`).
  # So for each display value `d`, we press every button `b` on it.
  step = values: builtins.concatMap (d: map (b: press b d) buttons) values;

  # Removes duplicates from a list of strings (like LINQ's `Distinct`).
  #
  # Trick: an attribute set can't have the same name twice. So we turn the list
  # into an attribute set with each string as a name, then read the names back.
  #
  # `{ name = d; value = null; }` is an attribute set literal (like an object
  # or dictionary): `key = value;` pairs, each ending in a semicolon.
  # `builtins.listToAttrs` turns a list of such { name, value } sets into one
  # attribute set:
  #     builtins.listToAttrs [ { name = "a"; value = 1; } ]  ==>  { a = 1; }
  # `builtins.attrNames` returns the names of an attribute set as a list
  # (sorted alphabetically).
  unique =
    list:
    builtins.attrNames (
      builtins.listToAttrs (
        map (d: {
          name = d;
          value = null;
        }) list
      )
    );

  # Sums a list of number strings.
  #
  # `builtins.foldl' f start list` is LINQ's `Aggregate`: it starts with the
  # accumulator `start`, then for each element `d` sets the accumulator to
  # `f acc d`. (The `'` is part of the name; it means "strict", i.e. the
  # accumulator is computed right away instead of lazily.)
  sum = list: builtins.foldl' (acc: d: acc + toInt d) 0 list;

  # ---------------------------------------------------------------------------
  # PART A: sum of the distinct values after pressing 1, 2 or 3 buttons
  # ---------------------------------------------------------------------------

  # Every display value after exactly 1, 2 and 3 presses, starting from "0".
  after1 = step [ "0" ];
  after2 = step after1;
  after3 = step after2;
  # `++` concatenates lists.
  a = sum (unique (after1 ++ after2 ++ after3));

  # ---------------------------------------------------------------------------
  # PART B: sum of every display value that can possibly be reached
  # ---------------------------------------------------------------------------
  #
  # This is a breadth-first search (BFS). The C# version uses a Queue and a
  # HashSet that are changed while it runs. In Nix nothing can be changed, so
  # instead we use a recursive function that receives the current state as
  # arguments and calls itself with the *new* state.
  #
  # We use an attribute set as our "HashSet" of seen values:
  #     { "0" = true; "7" = true; ... }
  # (The value `true` doesn't matter; only the names do.)
  toSet =
    list:
    builtins.listToAttrs (
      map (d: {
        name = d;
        value = true;
      }) list
    );

  # `seen`:     attribute set of all display values found so far
  # `frontier`: list of the values found in the previous round, i.e. the ones
  #             whose neighbours we haven't explored yet
  #
  # Each call explores one whole "level" of the search at once. Building a new
  # `seen` set copies it, so doing that once per level is much cheaper than
  # doing it once per value.
  explore =
    seen: frontier:
    # `==` compares values (lists too). `[ ]` is the empty list.
    if frontier == [ ] then
      # Nothing new was found last round, so we've found everything.
      seen
    else
      let
        # Everything one press away from the frontier that we haven't seen yet.
        #
        # `seen ? ${d}` checks whether the attribute set `seen` has an
        # attribute named by the value of `d` (like C#'s `ContainsKey(d)`).
        # `${d}` inserts the value of `d` as the name; plain `seen ? d` would
        # look for an attribute literally called "d".
        # `!` is boolean "not".
        next = builtins.filter (d: !(seen ? ${d})) (unique (step frontier));
      in
      # Recurse with the updated state.
      # `a // b` merges two attribute sets into a NEW one (`a` is not
      # changed). If both have the same name, the value from `b` wins.
      explore (seen // toSet next) next;

  # Start the search with only "0" seen and "0" as the frontier, then sum the
  # names of the resulting set.
  b = sum (builtins.attrNames (explore (toSet [ "0" ]) [ "0" ]));
in
# The value of the whole file: a string.
# `${...}` inside a string inserts the value of an expression (string
# interpolation, like C#'s `$"A: {a}"`). Only strings (and paths) can be
# inserted, so the integers are converted with `toString` first.
"A: ${toString a}\nB: ${toString b}\n"
