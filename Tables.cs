using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class PanelForm
{
    ComboBox tableSelector;
    Button addTable, editTable;
    Label tableHint;
    GrowTable selected, pendingTable;
    int pendingDuration;

    string TableTitle(GrowTable table) => string.IsNullOrWhiteSpace(table.Title)
        ? T("میز", "Table") + " " + (f.Tables.IndexOf(table) + 1) : table.Title;

    void CreateTableSelector()
    {
        tableSelector = Put(this, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = card },
            "", 22, 15, 172, 32, 10);
        tableSelector.SelectedIndexChanged += (_, _) =>
        {
            if (tableSelector.SelectedIndex < 0) return;
            selected = f.Tables[tableSelector.SelectedIndex];
            RefreshView();
        };
        addTable = ActionButton("", 202, 10, 100, () => EditTable(true));
        editTable = ActionButton("", 310, 10, 72, () => EditTable(false));
        tableHint = Put(this, new Label(), "", 10, 55, 384, 42, 9);
        selected = f.Tables[0];
    }

    void RefreshTableSelector()
    {
        addTable.Text = T("افزودن میز", "Add table");
        editTable.Text = T("ویرایش", "Edit");
        tableHint.Text = T("برای میزهایی با ماژول‌های یکسان، تعریف یک میز کافی است.",
            "One table is enough for tables with identical modules.");
        tableHint.RightToLeft = tableSelector.RightToLeft = ReadingDirection;
        tableSelector.Items.Clear();
        foreach (var table in f.Tables) tableSelector.Items.Add(TableTitle(table));
        tableSelector.SelectedIndex = f.Tables.IndexOf(selected);
        addTable.Enabled = f.Tables.Count < 12;
    }

    void EditTable(bool adding)
    {
        var table = adding ? new GrowTable() : selected;
        using var dialog = Dialog(adding ? addTable.Text : editTable.Text, 220);
        var name = Put(dialog, new TextBox { MaxLength = 24, RightToLeft = ReadingDirection, BackColor = card },
            "", 20, 44, 300, 32, 11);
        name.Text = adding ? T("میز", "Table") + " " + (f.Tables.Count + 1) : TableTitle(table);
        Put(dialog, new Label(), T("نام میز", "Table name"), 20, 8, 300, 30);
        Put(dialog, new Label { RightToLeft = ReadingDirection }, tableHint.Text, 12, 78, 316, 45, 9);
        if (!adding && f.Tables.Count > 1)
        {
            var remove = Put(dialog, new Button(), T("حذف میز", "Remove table"), 20, 125, 300, 32);
            remove.Click += (_, _) =>
            {
                if (MessageBox.Show(dialog, T("این میز و تایمر آن حذف شوند؟", "Remove this table and its timer?"),
                    TableTitle(table), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                if (pendingTable == table) CancelReset();
                f.Tables.Remove(table);
                selected = f.Tables[0];
                Save();
                RefreshTableSelector();
                dialog.Close();
            };
        }
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        table.Title = name.Text.Trim();
        if (adding) f.Tables.Add(table);
        selected = table;
        Save();
        RefreshTableSelector();
    }
}
