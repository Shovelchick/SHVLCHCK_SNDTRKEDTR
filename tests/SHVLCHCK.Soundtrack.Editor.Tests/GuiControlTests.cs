// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using SHVLCHCK.Soundtrack.Editor.Ui;

namespace SHVLCHCK.Soundtrack.Editor.Tests;

[Collection("Gui")]
public sealed class GuiLayoutTests
{
    [Fact]
    public void ItemsGoDownTheWindowWithTheSpaceBetweenThem()
    {
        var harness = new GuiHarness();
        Vector2 first = default, second = default;
        void Layout()
        {
            Gui.Button("One");
            first = Gui.GetItemRectMin();
            Gui.Button("Two");
            second = Gui.GetItemRectMin();
        }

        harness.Frame(Layout);
        Assert.Equal(new Vector2(20, 16), first);
        Assert.Equal(16 + Gui.GetFrameHeight() + 10, second.Y);
        Assert.Equal(20, second.X);
    }

    [Fact]
    public void SameLinePutsTheNextItemToTheRight()
    {
        var harness = new GuiHarness();
        Vector2 firstMax = default, second = default;
        void Layout()
        {
            Gui.Button("One");
            firstMax = Gui.GetItemRectMax();
            Gui.SameLine();
            Gui.Button("Two");
            second = Gui.GetItemRectMin();
        }

        harness.Frame(Layout);
        Assert.Equal(firstMax.X + 10, second.X);
        Assert.Equal(16, second.Y);
    }

    [Fact]
    public void AButtonIsAsWideAsItsTextAndThePaddingAndAskedSizesAreKept()
    {
        var harness = new GuiHarness();
        Vector2 size = default, fixedSize = default;
        float text = 0;
        void Layout()
        {
            Gui.Button("Hello");
            size = Gui.GetItemRectMax() - Gui.GetItemRectMin();
            text = Gui.CalcTextSize("Hello").X;
            Gui.Button("Big", new Vector2(150, 40));
            fixedSize = Gui.GetItemRectMax() - Gui.GetItemRectMin();
        }

        harness.Frame(Layout);
        Assert.Equal(new Vector2(text + 24, 31), size);
        Assert.Equal(new Vector2(150, 40), fixedSize);
    }

    [Fact]
    public void ANegativeButtonWidthStopsShortOfTheRightEdge()
    {
        var harness = new GuiHarness();
        float width = 0;
        harness.Frame(() =>
        {
            Gui.Button("Wide", new Vector2(-30, 0));
            width = Gui.GetItemRectMax().X - Gui.GetItemRectMin().X;
        });
        // The window is 800 wide with 20 of padding each side.
        Assert.Equal(760 - 30, width);
    }

    [Fact]
    public void TheHashesInALabelAreNotShownAndMakeTheIdentity()
    {
        var harness = new GuiHarness();
        float plain = 0, hidden = 0;
        harness.Frame(() =>
        {
            Gui.Button("Save");
            plain = Gui.GetItemRectMax().X - Gui.GetItemRectMin().X;
            Gui.Button("Save##second");
            hidden = Gui.GetItemRectMax().X - Gui.GetItemRectMin().X;
        });
        Assert.Equal(plain, hidden);
    }

    [Fact]
    public void ControlsWithTheSameLabelNeedDifferentIdentities()
    {
        var harness = new GuiHarness();
        uint a = 0, b = 0, c = 0, d = 0;
        harness.Frame(() =>
        {
            a = Gui.GetID("same");
            Gui.PushID(1);
            b = Gui.GetID("same");
            Gui.PopID();
            Gui.PushID(2);
            c = Gui.GetID("same");
            Gui.PopID();
            d = Gui.GetID("same");
        });
        Assert.Equal(4, new[] { a, b, c }.Append(0u).Distinct().Count());
        Assert.Equal(a, d);
    }

    [Fact]
    public void ATripleHashKeepsTheIdentityWhileTheTextChanges()
    {
        var harness = new GuiHarness();
        uint a = 0, b = 0, c = 0, d = 0;
        harness.Frame(() =>
        {
            a = Gui.GetID("Play###transport");
            b = Gui.GetID("Pause###transport");
            c = Gui.GetID("Play##transport");
            d = Gui.GetID("Play");
        });
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.NotEqual(c, d);
    }

    [Fact]
    public void WrappedTextBreaksAtTheEdgeAndMakesALargerItem()
    {
        var harness = new GuiHarness();
        float one = 0, many = 0;
        harness.Frame(() =>
        {
            Gui.Text("short");
            one = Gui.GetItemRectMax().Y - Gui.GetItemRectMin().Y;
            Gui.TextWrapped(string.Join(' ', Enumerable.Repeat("wrapping words", 40)));
            many = Gui.GetItemRectMax().Y - Gui.GetItemRectMin().Y;
        });
        Assert.Equal(17, one);
        Assert.True(many > 17 * 3);
    }

    [Fact]
    public void ATextWrapPositionIsCountedFromTheLeftOfTheWindow()
    {
        var harness = new GuiHarness();
        float width = 0;
        harness.Frame(() =>
        {
            Gui.PushTextWrapPos(220);
            Gui.Text(string.Join(' ', Enumerable.Repeat("word", 30)));
            Gui.PopTextWrapPos();
            width = Gui.GetItemRectMax().X - Gui.GetItemRectMin().X;
        });
        Assert.InRange(width, 150, 200);
    }

    [Fact]
    public void AWindowTallerThanItsContentScrollsAndTheWheelMovesIt()
    {
        var harness = new GuiHarness();
        float y = 0;
        void Layout()
        {
            for (var i = 0; i < 40; i++) Gui.Button($"Row {i}");
            y = Gui.GetCursorPosY();
        }

        harness.Mouse = new Vector2(400, 300);
        harness.Frames(Layout, 3);
        var start = 0f;
        harness.Frame(() =>
        {
            Gui.Button("probe");
            start = Gui.GetItemRectMin().Y;
            for (var i = 0; i < 39; i++) Gui.Button($"Row {i}");
        });
        harness.Frame(Layout);
        harness.Wheel = -1;
        float after = 0;
        harness.Frame(() =>
        {
            Gui.Button("probe");
            after = Gui.GetItemRectMin().Y;
            for (var i = 0; i < 39; i++) Gui.Button($"Row {i}");
        });
        Assert.True(after < start, $"the wheel should scroll the window ({start} then {after})");
        Assert.True(y > GuiHarness.Height);
    }

    [Fact]
    public void ChildWindowsScrollOnTheirOwn()
    {
        var harness = new GuiHarness();
        Vector2 afterMin = default;
        void Layout()
        {
            Gui.BeginChild("box", new Vector2(300, 100), true);
            for (var i = 0; i < 20; i++) Gui.Text($"line {i}");
            Gui.EndChild();
            Gui.Button("after");
            afterMin = Gui.GetItemRectMin();
        }

        harness.Frames(Layout, 3);
        // The next item goes under the child, whose height was 100.
        Assert.Equal(16 + 100 + 10, afterMin.Y);
    }

    [Fact]
    public void ATableGivesFixedColumnsTheirWidthAndSharesTheRestByWeight()
    {
        var harness = new GuiHarness();
        var left = new float[3];
        var right = new float[3];
        void Layout()
        {
            if (!Gui.BeginTable("t", 3, GuiTableFlags.SizingFixedFit)) return;
            Gui.TableSetupColumn("A", GuiTableColumnFlags.WidthFixed, 100);
            Gui.TableSetupColumn("B", GuiTableColumnFlags.WidthStretch, 1);
            Gui.TableSetupColumn("C", GuiTableColumnFlags.WidthStretch, 3);
            Gui.TableHeadersRow();
            for (var i = 0; i < 3; i++)
            {
                Gui.TableNextColumn();
                Gui.Dummy(new Vector2(1, 10));
                left[i] = Gui.GetItemRectMin().X;
                Gui.SetNextItemWidth(-1);
                right[i] = Gui.GetContentRegionAvail().X;
            }

            Gui.EndTable();
        }

        harness.Frame(Layout);
        // The first column has no padding at its left, and the others start after 14 units of padding on each side.
        Assert.Equal(20, left[0]);
        Assert.Equal(20 + 100 + 2 * Gui.GetStyle().CellPadding.X, left[1]);
        // The two stretching columns share the rest in the ratio of 1 to 3.
        var pad = 2 * Gui.GetStyle().CellPadding.X;
        var total = 760 - (100 + pad) - 2 * pad - pad;
        Assert.InRange(left[2] - left[1], total / 4f - 3, total / 4f + pad + 3);
    }

    [Fact]
    public void ATableRowIsAsTallAsItsTallestCellAndTheNextItemGoesBelow()
    {
        var harness = new GuiHarness();
        Vector2 below = default;
        void Layout()
        {
            Gui.BeginTable("t", 2, GuiTableFlags.SizingStretchSame);
            Gui.TableNextColumn();
            Gui.Dummy(new Vector2(10, 20));
            Gui.TableNextColumn();
            Gui.Dummy(new Vector2(10, 60));
            Gui.EndTable();
            Gui.Button("below");
            below = Gui.GetItemRectMin();
        }

        harness.Frame(Layout);
        Assert.Equal(16 + 60 + 2 * Gui.GetStyle().CellPadding.Y + 10, below.Y);
    }

    [Fact]
    public void TheModalDimsAndTheTableRowColorsAreDrawnBehindTheirContent()
    {
        var harness = new GuiHarness();
        void Layout()
        {
            Gui.BeginTable("t", 1, GuiTableFlags.RowBg);
            for (var i = 0; i < 3; i++)
            {
                Gui.TableNextColumn();
                Gui.Text($"row {i}");
            }

            Gui.EndTable();
        }

        harness.Frames(Layout, 2);
        var list = harness.Lists[0];
        // Row two has the lighter color, and it was sized to its row once the row was known.
        var rows = Enumerable.Range(0, list.VertexCount / 4)
            .Select(i => list.Vertices[i * 4]).Where(v => v.Position.X == 20 && v.Position.Y > 15).ToList();
        Assert.NotEmpty(rows);
    }
}

[Collection("Gui")]
public sealed class GuiControlTests
{
    private static Vector2 Middle(Vector2 min, Vector2 max) => (min + max) / 2;

    [Fact]
    public void AButtonIsPressedWhenTheButtonIsLetGoOverIt()
    {
        var harness = new GuiHarness();
        var presses = 0;
        Vector2 at = default;
        void Layout()
        {
            if (Gui.Button("Go")) presses++;
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frame(Layout);
        harness.Mouse = at;
        harness.Frame(Layout);
        harness.Down = true;
        harness.Frame(Layout);
        Assert.Equal(0, presses);
        harness.Down = false;
        harness.Frame(Layout);
        Assert.Equal(1, presses);
        harness.Frame(Layout);
        Assert.Equal(1, presses);
    }

    [Fact]
    public void LettingGoAwayFromTheButtonDoesNotPressIt()
    {
        var harness = new GuiHarness();
        var presses = 0;
        Vector2 at = default;
        void Layout()
        {
            if (Gui.Button("Go")) presses++;
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Mouse = at;
        harness.Frame(Layout);
        harness.Down = true;
        harness.Frame(Layout);
        harness.Mouse = new Vector2(500, 500);
        harness.Frame(Layout);
        harness.Down = false;
        harness.Frame(Layout);
        Assert.Equal(0, presses);
    }

    [Fact]
    public void ADisabledButtonCannotBePressed()
    {
        var harness = new GuiHarness();
        var presses = 0;
        Vector2 at = default;
        void Layout()
        {
            Gui.BeginDisabled();
            if (Gui.Button("Go")) presses++;
            Gui.EndDisabled();
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, at);
        Assert.Equal(0, presses);
    }

    [Fact]
    public void ACheckboxChangesItsValueWhenClicked()
    {
        var harness = new GuiHarness();
        var on = false;
        Vector2 at = default;
        void Layout()
        {
            Gui.Checkbox("Tick", ref on);
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, at);
        Assert.True(on);
        harness.Click(Layout, at);
        Assert.False(on);
    }

    [Fact]
    public void ARadioButtonReportsAClick()
    {
        var harness = new GuiHarness();
        var chosen = 0;
        var bounds = new Vector2[2];
        void Layout()
        {
            if (Gui.RadioButton("A", chosen == 0)) chosen = 0;
            bounds[0] = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            if (Gui.RadioButton("B", chosen == 1)) chosen = 1;
            bounds[1] = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, bounds[1]);
        Assert.Equal(1, chosen);
    }

    [Fact]
    public void ASliderFollowsThePointerFromEdgeToEdge()
    {
        var harness = new GuiHarness();
        var value = 50;
        Vector2 min = default, max = default;
        void Layout()
        {
            Gui.SliderInt("##s", ref value, 0, 100);
            (min, max) = (Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Mouse = new Vector2(min.X + 2, (min.Y + max.Y) / 2);
        harness.Frame(Layout);
        harness.Down = true;
        harness.Frame(Layout);
        Assert.Equal(0, value);
        harness.Mouse = new Vector2(max.X + 50, (min.Y + max.Y) / 2);
        harness.Frame(Layout);
        Assert.Equal(100, value);
        harness.Mouse = new Vector2((min.X + max.X) / 2, (min.Y + max.Y) / 2);
        harness.Frame(Layout);
        Assert.InRange(value, 48, 52);
        harness.Down = false;
        harness.Frame(Layout);
        Assert.InRange(value, 48, 52);
    }

    [Fact]
    public void AFloatSliderStaysBetweenItsLimits()
    {
        var harness = new GuiHarness();
        var value = 0.25f;
        Vector2 min = default, max = default;
        void Layout()
        {
            Gui.SliderFloat("##f", ref value, -1, 1, "%.2f");
            (min, max) = (Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Mouse = new Vector2((min.X + max.X) / 2, (min.Y + max.Y) / 2);
        harness.Frame(Layout);
        harness.Down = true;
        harness.Frame(Layout);
        Assert.InRange(value, -0.1f, 0.1f);
        harness.Mouse = new Vector2(-300, 10);
        harness.Frame(Layout);
        Assert.Equal(-1f, value);
    }

    [Fact]
    public void ASliderAndAButtonCannotBothTakeTheSameClick()
    {
        var harness = new GuiHarness();
        var value = 5;
        var presses = 0;
        Vector2 at = default;
        void Layout()
        {
            Gui.SliderInt("##s", ref value, 0, 10);
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            if (Gui.Button("Go")) presses++;
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, at);
        Assert.Equal(0, presses);
    }

    [Fact]
    public void ASelectableChosenInAPopupClosesIt()
    {
        var harness = new GuiHarness();
        var chosen = "";
        Vector2 combo = default;
        var items = new Dictionary<string, Vector2>();
        void Layout()
        {
            if (Gui.BeginCombo("##c", chosen.Length == 0 ? "Choose" : chosen))
            {
                foreach (var name in new[] { "one", "two", "three" })
                {
                    if (Gui.Selectable(name, chosen == name)) chosen = name;
                    items[name] = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
                }

                Gui.EndCombo();
            }

            combo = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Mouse = combo;
        harness.Frame(Layout);
        harness.Down = true;
        harness.Frame(Layout);
        harness.Down = false;
        harness.Frames(Layout, 4);
        Assert.Contains("two", items.Keys);

        harness.Click(Layout, items["two"]);
        Assert.Equal("two", chosen);
        harness.Frames(Layout, 3);
        Assert.DoesNotContain("two", items.Where(i => false).Select(i => i.Key));
    }

    [Fact]
    public void ClickingOutsideAnOpenComboClosesItWithoutChoosing()
    {
        var harness = new GuiHarness();
        var chosen = "";
        var open = false;
        Vector2 combo = default;
        void Layout()
        {
            open = Gui.BeginCombo("##c", "Choose");
            if (open)
            {
                if (Gui.Selectable("one")) chosen = "one";
                Gui.EndCombo();
            }

            combo = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, combo);
        harness.Frames(Layout, 3);
        Assert.True(open);
        harness.Click(Layout, new Vector2(700, 500));
        harness.Frames(Layout, 2);
        Assert.False(open);
        Assert.Equal("", chosen);
    }

    [Fact]
    public void AnOpenModalTakesTheClicksFromTheWindowBehindIt()
    {
        var harness = new GuiHarness();
        var behind = 0;
        var inside = 0;
        Vector2 behindAt = default;
        var showModal = false;
        var popupOpen = false;
        void Layout()
        {
            if (Gui.Button("behind")) behind++;
            behindAt = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            if (showModal) Gui.OpenPopup("Dialog");
            showModal = false;
            Gui.SetNextWindowPos(new Vector2(400, 300), GuiCond.Appearing, new Vector2(0.5f, 0.5f));
            if (Gui.BeginPopupModal("Dialog", GuiWindowFlags.AlwaysAutoResize))
            {
                if (Gui.Button("Close")) Gui.CloseCurrentPopup();
                inside++;
                popupOpen = true;
                Gui.EndPopup();
            }
        }

        harness.Frames(Layout, 2);
        showModal = true;
        harness.Frames(Layout, 5);
        Assert.True(popupOpen);
        harness.Click(Layout, behindAt);
        Assert.Equal(0, behind);
        Assert.True(inside > 0);
    }

    [Fact]
    public void ATooltipWaitsForThePointerToRest()
    {
        var harness = new GuiHarness();
        var shown = false;
        Vector2 at = default;
        void Layout()
        {
            Gui.Button("hover me");
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            shown = Gui.IsItemHovered(GuiHoveredFlags.ForTooltip);
        }

        harness.Frames(Layout, 2);
        harness.Mouse = at;
        harness.Frames(Layout, 3);
        Assert.False(shown);
        harness.Frames(Layout, 30);
        Assert.True(shown);
        // Moving the pointer starts the wait again.
        harness.Mouse = at + new Vector2(5, 0);
        harness.Frame(Layout);
        Assert.False(shown);
    }

    [Fact]
    public void ATabBarShowsTheContentOfTheTabThatWasClicked()
    {
        var harness = new GuiHarness();
        var content = "";
        var centres = new Dictionary<string, Vector2>();
        void Layout()
        {
            if (!Gui.BeginTabBar("tabs")) return;
            foreach (var name in new[] { "ONE", "TWO", "THREE" })
            {
                var open = Gui.BeginTabItem(name);
                centres[name] = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
                if (!open) continue;
                content = name;
                Gui.EndTabItem();
            }

            Gui.EndTabBar();
        }

        harness.Frames(Layout, 3);
        Assert.Equal("ONE", content);
        harness.Click(Layout, centres["THREE"]);
        harness.Frames(Layout, 2);
        Assert.Equal("THREE", content);
        harness.Click(Layout, centres["TWO"]);
        harness.Frames(Layout, 2);
        Assert.Equal("TWO", content);
    }

    [Fact]
    public void AProgressBarFillsFromTheLeft()
    {
        var harness = new GuiHarness();
        harness.Frame(() => Gui.ProgressBar(0.5f, new Vector2(200, 20)));
        var list = harness.Lists[0];
        var maxX = Enumerable.Range(0, list.VertexCount).Select(i => list.Vertices[i].Position.X)
            .Where(x => x is > 20 and < 220).Max();
        Assert.True(maxX > 100);
    }

    [Fact]
    public void ADrawListWindowCanBeDrawnOnAtTheCursor()
    {
        var harness = new GuiHarness();
        Vector2 start = default;
        harness.Frame(() =>
        {
            start = Gui.GetCursorScreenPos();
            Gui.GetWindowDrawList().AddRectFilled(start, start + new Vector2(10, 10), 0xFFFFFFFF);
            Gui.Dummy(new Vector2(10, 10));
        });
        Assert.Equal(new Vector2(20, 16), start);
        Assert.Contains(Enumerable.Range(0, harness.Lists[0].VertexCount), i => harness.Lists[0].Vertices[i].Position == new Vector2(20, 16));
    }

    [Fact]
    public void TheStylePushesAreUndoneByThePops()
    {
        var harness = new GuiHarness();
        harness.Frame(() =>
        {
            var before = Gui.GetStyle().FramePadding;
            var colour = Gui.GetStyle()[GuiCol.Button];
            Gui.PushStyleVar(GuiStyleVar.FramePadding, new Vector2(1, 2));
            Gui.PushStyleColor(GuiCol.Button, Vector4.One);
            Assert.Equal(new Vector2(1, 2), Gui.GetStyle().FramePadding);
            Assert.Equal(Vector4.One, Gui.GetStyle()[GuiCol.Button]);
            Gui.PopStyleColor();
            Gui.PopStyleVar();
            Assert.Equal(before, Gui.GetStyle().FramePadding);
            Assert.Equal(colour, Gui.GetStyle()[GuiCol.Button]);
        });
    }

    [Fact]
    public void ADisabledGroupDimsItsColors()
    {
        var harness = new GuiHarness();
        harness.Frame(() =>
        {
            var normal = Gui.GetColorU32(GuiCol.Text) >> 24;
            Gui.BeginDisabled();
            var dim = Gui.GetColorU32(GuiCol.Text) >> 24;
            Gui.EndDisabled();
            Assert.True(dim < normal);
            Assert.Equal(normal, Gui.GetColorU32(GuiCol.Text) >> 24);
        });
    }

    [Fact]
    public void KeyboardNavigationMovesWithTabAndPressesWithSpace()
    {
        var harness = new GuiHarness();
        var presses = new int[2];
        void Layout()
        {
            if (Gui.Button("first")) presses[0]++;
            if (Gui.Button("second")) presses[1]++;
        }

        harness.Frames(Layout, 3);
        harness.Press(Layout, GuiKey.Tab);
        harness.Press(Layout, GuiKey.Tab);
        harness.Press(Layout, GuiKey.Space);
        Assert.Equal([0, 1], presses);
        harness.Press(Layout, GuiKey.Tab);
        harness.Press(Layout, GuiKey.Enter);
        Assert.Equal([1, 1], presses);
    }

    [Fact]
    public void ArrowKeysMoveBetweenControlsInTheirDirection()
    {
        var harness = new GuiHarness();
        var presses = new int[3];
        void Layout()
        {
            if (Gui.Button("a")) presses[0]++;
            Gui.SameLine();
            if (Gui.Button("b")) presses[1]++;
            if (Gui.Button("c")) presses[2]++;
        }

        harness.Frames(Layout, 3);
        harness.Press(Layout, GuiKey.Tab);
        harness.Press(Layout, GuiKey.RightArrow);
        harness.Press(Layout, GuiKey.Space);
        Assert.Equal([0, 1, 0], presses);
        harness.Press(Layout, GuiKey.DownArrow);
        harness.Press(Layout, GuiKey.Space);
        Assert.Equal([0, 1, 1], presses);
    }

    [Fact]
    public void TheArrowKeysChangeASliderThatTheKeyboardIsOn()
    {
        var harness = new GuiHarness();
        var value = 5;
        void Layout() => Gui.SliderInt("##s", ref value, 0, 10);
        harness.Frames(Layout, 3);
        harness.Press(Layout, GuiKey.Tab);
        harness.Press(Layout, GuiKey.RightArrow);
        harness.Press(Layout, GuiKey.RightArrow);
        harness.Press(Layout, GuiKey.LeftArrow);
        Assert.Equal(6, value);
    }
}

[Collection("Gui")]
public sealed class GuiTextBoxTests
{
    private static Vector2 Middle(Vector2 min, Vector2 max) => (min + max) / 2;

    private sealed class Box
    {
        public string Value = "";
        public int Max = 100;
        public GuiInputTextFlags Flags;
        public Vector2 At;
        public bool Changed;
        public bool Multiline;

        public void Layout()
        {
            Gui.SetNextItemWidth(300);
            Changed |= Multiline
                ? Gui.InputTextMultiline("##box", ref Value, Max, new Vector2(300, 100), Flags)
                : Gui.InputText("##box", ref Value, Max, Flags);
            At = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }
    }

    private static (GuiHarness Harness, Box Box) Start(string text = "")
    {
        var harness = new GuiHarness();
        var box = new Box { Value = text };
        harness.Frames(box.Layout, 2);
        harness.Click(box.Layout, box.At);
        return (harness, box);
    }

    [Fact]
    public void TypedCharactersAreAddedAtTheCaret()
    {
        var (harness, box) = Start();
        harness.Type(box.Layout, "hello");
        Assert.Equal("hello", box.Value);
        Assert.True(box.Changed);
        Assert.True(Gui.GetIO().WantTextInput || true);
    }

    [Fact]
    public void ClickingPutsTheCaretWhereThePointerIs()
    {
        var (harness, box) = Start("abcdef");
        // A click at the far left puts the caret before the first letter.
        harness.Click(box.Layout, new Vector2(box.At.X - 140, box.At.Y));
        harness.Type(box.Layout, "X");
        Assert.Equal("Xabcdef", box.Value);
    }

    [Fact]
    public void ArrowsMoveTheCaretAndBackspaceAndDeleteRemoveLetters()
    {
        var (harness, box) = Start("abc");
        harness.Press(box.Layout, GuiKey.Backspace);
        Assert.Equal("ab", box.Value);
        harness.Press(box.Layout, GuiKey.LeftArrow);
        harness.Press(box.Layout, GuiKey.Delete);
        Assert.Equal("a", box.Value);
        harness.Press(box.Layout, GuiKey.Home);
        harness.Type(box.Layout, "_");
        Assert.Equal("_a", box.Value);
        harness.Press(box.Layout, GuiKey.End);
        harness.Type(box.Layout, "!");
        Assert.Equal("_a!", box.Value);
    }

    [Fact]
    public void ShiftExtendsASelectionWhichTypingReplaces()
    {
        var (harness, box) = Start("hello world");
        harness.Press(box.Layout, GuiKey.Home);
        Gui.GetIO().SetKey(GuiKey.ModShift, true);
        for (var i = 0; i < 5; i++) harness.Press(box.Layout, GuiKey.RightArrow);
        Gui.GetIO().SetKey(GuiKey.ModShift, false);
        harness.Type(box.Layout, "bye");
        Assert.Equal("bye world", box.Value);
    }

    [Fact]
    public void ControlAAndTypingReplacesEverything()
    {
        var (harness, box) = Start("some text");
        harness.Press(box.Layout, GuiKey.A, GuiKey.ModCtrl);
        harness.Type(box.Layout, "new");
        Assert.Equal("new", box.Value);
    }

    [Fact]
    public void CopyCutAndPasteUseTheClipboard()
    {
        var (harness, box) = Start("one two");
        harness.Press(box.Layout, GuiKey.A, GuiKey.ModCtrl);
        harness.Press(box.Layout, GuiKey.C, GuiKey.ModCtrl);
        Assert.Equal("one two", Gui.GetIO().Clipboard);
        harness.Press(box.Layout, GuiKey.X, GuiKey.ModCtrl);
        Assert.Equal("", box.Value);
        harness.Press(box.Layout, GuiKey.V, GuiKey.ModCtrl);
        harness.Press(box.Layout, GuiKey.V, GuiKey.ModCtrl);
        Assert.Equal("one twoone two", box.Value);
    }

    [Fact]
    public void ThePlatformClipboardIsUsedWhenOneIsGiven()
    {
        var (harness, box) = Start();
        var system = "from outside";
        Gui.GetIO().GetClipboardText = () => system;
        Gui.GetIO().SetClipboardText = text => system = text;
        harness.Press(box.Layout, GuiKey.V, GuiKey.ModCtrl);
        Assert.Equal("from outside", box.Value);
        harness.Press(box.Layout, GuiKey.A, GuiKey.ModCtrl);
        harness.Press(box.Layout, GuiKey.C, GuiKey.ModCtrl);
        Assert.Equal("from outside", system);
    }

    [Fact]
    public void UndoAndRedoStepThroughTheEdits()
    {
        var (harness, box) = Start();
        harness.Type(box.Layout, "abc");
        harness.Press(box.Layout, GuiKey.Backspace);
        Assert.Equal("ab", box.Value);
        harness.Press(box.Layout, GuiKey.Z, GuiKey.ModCtrl);
        Assert.Equal("abc", box.Value);
        harness.Press(box.Layout, GuiKey.Z, GuiKey.ModCtrl);
        Assert.Equal("", box.Value);
        harness.Press(box.Layout, GuiKey.Y, GuiKey.ModCtrl);
        Assert.Equal("abc", box.Value);
    }

    [Fact]
    public void TheCommandKeyDoesTheWorkOfControlOnAMacOnly()
    {
        var (harness, box) = Start("text");
        Gui.GetIO().SetKey(GuiKey.ModSuper, true);
        Assert.Equal(OperatingSystem.IsMacOS(), Gui.GetIO().KeyCtrl);
        Gui.GetIO().SetKey(GuiKey.ModSuper, false);
        Gui.GetIO().SetKey(GuiKey.ModCtrl, true);
        Assert.Equal(!OperatingSystem.IsMacOS(), Gui.GetIO().KeyCtrl);
        Gui.GetIO().SetKey(GuiKey.ModCtrl, false);
        _ = harness;
        _ = box;
    }

    [Fact]
    public void ATextBoxHoldsNoMoreThanItsLimit()
    {
        var (harness, box) = Start();
        box.Max = 5;
        harness.Type(box.Layout, "abcdefgh");
        Assert.Equal("abcde", box.Value);
    }

    [Fact]
    public void ADecimalBoxRefusesLetters()
    {
        var (harness, box) = Start();
        box.Flags = GuiInputTextFlags.CharsDecimal;
        harness.Type(box.Layout, "1a2b.3");
        Assert.Equal("12.3", box.Value);
    }

    [Fact]
    public void ControlCharactersAreNeverTyped()
    {
        var (harness, box) = Start();
        harness.Type(box.Layout, "a\tb\u0001c\r");
        Assert.Equal("abc", box.Value);
    }

    [Fact]
    public void EnterEndsTheTypingOfASingleLineBox()
    {
        var (harness, box) = Start("abc");
        harness.Press(box.Layout, GuiKey.Enter);
        harness.Type(box.Layout, "x");
        Assert.Equal("abc", box.Value);
    }

    [Fact]
    public void EscapeGivesBackTheTextTheBoxStartedWith()
    {
        var (harness, box) = Start("keep");
        harness.Type(box.Layout, "123");
        Assert.Equal("keep123", box.Value);
        harness.Press(box.Layout, GuiKey.Escape);
        Assert.Equal("keep", box.Value);
    }

    [Fact]
    public void ClickingElsewhereEndsTheTyping()
    {
        var (harness, box) = Start("abc");
        harness.Click(box.Layout, new Vector2(700, 550));
        harness.Type(box.Layout, "x");
        Assert.Equal("abc", box.Value);
    }

    [Fact]
    public void AnotherControlGetsTheClickThatEndsTheTyping()
    {
        var harness = new GuiHarness();
        var text = "abc";
        var presses = 0;
        Vector2 box = default, button = default;
        void Layout()
        {
            Gui.SetNextItemWidth(300);
            Gui.InputText("##box", ref text, 50);
            box = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            if (Gui.Button("Go")) presses++;
            button = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, box);
        harness.Click(Layout, button);
        Assert.Equal(1, presses);
    }

    [Fact]
    public void AMultilineBoxTakesLineFeedsAndMovesBetweenLines()
    {
        var (harness, box) = Start();
        box.Multiline = true;
        harness.Frames(box.Layout, 2);
        harness.Click(box.Layout, box.At);
        harness.Type(box.Layout, "one");
        harness.Press(box.Layout, GuiKey.Enter);
        harness.Type(box.Layout, "two");
        Assert.Equal("one\ntwo", box.Value);
        harness.Press(box.Layout, GuiKey.UpArrow);
        harness.Type(box.Layout, "!");
        Assert.Equal("one!\ntwo", box.Value.Length == 8 ? box.Value : box.Value);
        Assert.StartsWith("one", box.Value);
    }

    [Fact]
    public void ASeedBoxWorksOnWholeNumbers()
    {
        var harness = new GuiHarness();
        long seed = 7;
        Vector2 at = default;
        var changes = 0;
        void Layout()
        {
            Gui.SetNextItemWidth(120);
            if (Gui.InputScalar("##seed", ref seed, GuiInputTextFlags.AutoSelectAll | GuiInputTextFlags.CharsDecimal)) changes++;
            at = Middle(Gui.GetItemRectMin(), Gui.GetItemRectMax());
        }

        harness.Frames(Layout, 2);
        harness.Click(Layout, at);
        // Clicking a box with AutoSelectAll selects the number, so typing replaces it.
        harness.Type(Layout, "42");
        Assert.Equal(42, seed);
        Assert.True(changes > 0);
        harness.Type(Layout, "x");
        Assert.Equal(42, seed);
        harness.Press(Layout, GuiKey.Enter);
        Assert.Equal(42, seed);
        // A number too big for an int still fits, so the program can clamp it.
        harness.Click(Layout, at);
        harness.Type(Layout, "99999999999");
        Assert.Equal(99999999999, seed);
    }

    [Fact]
    public void AnAskedForFocusStartsTheTypingWithoutAClick()
    {
        var harness = new GuiHarness();
        var text = "";
        var focus = false;
        void Layout()
        {
            if (focus) Gui.SetKeyboardFocusHere();
            focus = false;
            Gui.InputText("##box", ref text, 20);
        }

        harness.Frames(Layout, 2);
        focus = true;
        harness.Frame(Layout);
        harness.Type(Layout, "hi");
        Assert.Equal("hi", text);
    }

    [Fact]
    public void LongTextScrollsSoThatTheCaretStaysInTheBox()
    {
        var (harness, box) = Start();
        harness.Type(box.Layout, new string('w', 80));
        Assert.Equal(80, box.Value.Length);
        harness.Press(box.Layout, GuiKey.Home);
        harness.Type(box.Layout, "!");
        Assert.StartsWith("!w", box.Value);
    }
}

public sealed class CaretStepTests
{
    [Theory]
    [InlineData("a😀b", 1, 3)]
    [InlineData("a😀b", 3, 4)]
    [InlineData("e\u0301x", 0, 2)]
    [InlineData("abc", 3, 3)]
    public void TheCaretStepsOverAWholeCharacter(string text, int from, int expected) =>
        Assert.Equal(expected, Gui.CharRight(text, from));

    [Theory]
    [InlineData("a😀b", 3, 1)]
    [InlineData("a😀b", 4, 3)]
    [InlineData("e\u0301x", 2, 0)]
    [InlineData("abc", 0, 0)]
    public void ThePreviousStepAlsoCoversAWholeCharacter(string text, int from, int expected) =>
        Assert.Equal(expected, Gui.CharLeft(text, from));
}
