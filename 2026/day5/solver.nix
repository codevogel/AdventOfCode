# This is an AI-generated nix-equivalent to my original Solver.cs
# Its purpose is to learn the Nix language.
# See ./solver-annotated.nix for a commented version of this file
# which explains the code in detail.

let
  firstLine = builtins.head (builtins.split "\n" (builtins.readFile ./input.txt));

  buttonStrings = builtins.filter (s: builtins.isString s && s != "") (builtins.split " " firstLine);

  toInt = s: builtins.fromJSON (builtins.head (builtins.match "0*([0-9]+)" s));

  toOct = n: if n < 8 then toString n else toOct (n / 8) + toString (n - n / 8 * 8);

  char = s: i: builtins.substring i 1 s;

  parseButton =
    raw:
    let
      s = builtins.substring 1 (builtins.stringLength raw - 2) raw;
      op = char s 0;
      arg = toInt (char s 1);
      len = builtins.stringLength s;
    in
    if len == 1 then
      (d: if d == "0" then s else d + s)
    else if op == "*" then
      (d: toString (toInt d * arg))
    else if op == "/" then
      (d: toString (toInt d / arg))
    else if s == "oct" then
      (d: toOct (toInt d))
    else if s == "bksp" then
      (
        d: if builtins.stringLength d > 1 then builtins.substring 0 (builtins.stringLength d - 1) d else "0"
      )
    else
      (d: builtins.replaceStrings [ (char s 0) ] [ (char s 3) ] d);

  press =
    button: d:
    let
      r = button d;
    in
    if builtins.stringLength r > 4 then d else r;

  buttons = map parseButton buttonStrings;

  step = values: builtins.concatMap (d: map (b: press b d) buttons) values;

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

  sum = list: builtins.foldl' (acc: d: acc + toInt d) 0 list;

  after1 = step [ "0" ];
  after2 = step after1;
  after3 = step after2;
  a = sum (unique (after1 ++ after2 ++ after3));

  toSet =
    list:
    builtins.listToAttrs (
      map (d: {
        name = d;
        value = true;
      }) list
    );

  explore =
    seen: frontier:
    if frontier == [ ] then
      seen
    else
      let
        next = builtins.filter (d: !(seen ? ${d})) (unique (step frontier));
      in
      explore (seen // toSet next) next;

  b = sum (builtins.attrNames (explore (toSet [ "0" ]) [ "0" ]));
in
"A: ${toString a}\nB: ${toString b}\n"
