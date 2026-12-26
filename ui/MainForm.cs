using System.Data;
using MySqlConnector;

namespace HotelRestaurant;

internal sealed class MainForm : Form
{
    private readonly HotelStore store;
    private readonly Color dark = Color.FromArgb(21, 48, 54);
    private readonly Color accent = Color.FromArgb(0, 105, 94);
    private readonly Color gray = Color.FromArgb(77, 98, 100);
    private readonly Color pale = Color.FromArgb(230, 242, 238);
    private readonly Color paper = Color.FromArgb(243, 246, 245);
    private readonly Panel nav = new Panel();
    private readonly Panel body = new Panel();
    private readonly Panel edit = new Panel();
    private readonly DataGridView list = new DataGridView();
    private readonly DateTimePicker date = new DateTimePicker();
    private readonly Label title, status, count;
    private readonly string[] pages = { "Bookings", "Guests", "Rooms", "Menu", "Food orders", "Checkout" };
    private int current;
    private bool drawing;
    private DateTime Day => date.Value.Date;

    public MainForm(HotelStore database)
    {
        store = database;
        Text = "Hotel Desk   |   Hotel and Restaurant Management";
        BackColor = paper;
        Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel);
        ForeColor = dark;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0,0,1280,800);
        ClientSize = new Size(Math.Min(1240, Math.Max(screen.Width - 54, 960)),
                              Math.Min(760, Math.Max(screen.Height - 64, 580)));
        MinimumSize = new Size(948, 590);
        nav.SetBounds(0,0,172,ClientSize.Height);
        nav.BackColor=dark;
        nav.Anchor=AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
        Controls.Add(nav);
        LabelOn(nav,"Hotel Desk",17,17,150,38,15.5f,true,Color.White);
        LabelOn(nav,"FRONT OFFICE",19,53,143,24,9,true,Color.FromArgb(166,211,200));
        for (int i=0;i<pages.Length;i++)
        {
            int page = i;
            var b=ActionButton(nav,"page"+i,"   "+pages[i],10,113+i*49,152,42,()=>ShowPage(page));
            b.TextAlign=ContentAlignment.MiddleLeft;
        }
        var brand=LabelOn(nav,store.Hotel.HotelName,19,ClientSize.Height-83,142,30,10,true,Color.White);
        brand.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
        var city=LabelOn(nav,store.Hotel.Location,19,ClientSize.Height-55,142,24,9,false,Color.FromArgb(179,212,203));
        city.Anchor=brand.Anchor;

        int right=ClientSize.Width-22;
        title=LabelOn(this,"Bookings",194,14,320,46,22,true,dark);
        count=LabelOn(this,"",196,59,390,23,9,false,gray);
        var dayLabel=LabelOn(this,"Desk date",right-394,25,96,33,10,true,gray);
        dayLabel.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        ConfigureDate(date,"day",Day,right-296,26,165);
        date.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        date.Font=new Font("Segoe UI",16,GraphicsUnit.Pixel);
        Controls.Add(date);
        date.ValueChanged+=(_,_)=> { if (!drawing) Safe(()=>ShowPage(current)); };
        var refresh=ActionButton(this,"refresh","Refresh",right-114,22,114,36,()=>ShowPage(current),false);
        refresh.Anchor=AnchorStyles.Top|AnchorStyles.Right;

        body.SetBounds(194,94,ClientSize.Width-555,ClientSize.Height-150);
        body.BackColor=Color.White;
        body.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        Controls.Add(body);
        Table(list);
        list.Name="records";
        list.Dock=DockStyle.Fill;
        body.Controls.Add(list);

        edit.SetBounds(right-320,94,320,ClientSize.Height-150);
        edit.Anchor=AnchorStyles.Top|AnchorStyles.Right|AnchorStyles.Bottom;
        edit.BackColor=Color.White;
        edit.AutoScroll=true;
        Controls.Add(edit);
        status=LabelOn(this,"",194,ClientSize.Height-49,ClientSize.Width-216,42,10,true,accent);
        status.Name="status";
        status.Anchor=AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
        ShowPage(0);
    }

    private Label LabelOn(Control parent,string text,int x,int y,int w,int h,float size=10,
        bool bold=false, Color? color=null)
    {
        var label=new Label { Text=text, AutoEllipsis=true, UseMnemonic=false,
            TextAlign=ContentAlignment.MiddleLeft, ForeColor=color??dark,
            Font=new Font("Segoe UI",size*1.5f,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel) };
        label.SetBounds(x,y,w,h);
        parent.Controls.Add(label);
        return label;
    }

    private Label Caption(string text,int y,int h=23) => LabelOn(edit,text,17,y,272,h,9.6f,true,gray);
    private void Heading(string text) => LabelOn(edit,text,16,12,279,37,15,true,dark);

    private Button ActionButton(Control parent,string name,string text,int x,int y,int w,int h,Action action,bool main=true)
    {
        var button=new Button { Name=name, Text=text, ForeColor=main?Color.White:accent, BackColor=main?accent:pale,
            FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel), Cursor=Cursors.Hand };
        button.FlatAppearance.BorderSize=0;
        button.SetBounds(x,y,w,h);
        button.Click+=(_,_)=>Safe(action);
        parent.Controls.Add(button);
        return button;
    }

    private void Message(string text,bool error=false)
    {
        status.Text=text;
        status.ForeColor=error ? Color.FromArgb(161,49,30) : accent;
    }

    private void Safe(Action action)
    {
        try { action(); }
        catch(MySqlException e) when(e.Number==1062) { Message("That number or invoice already exists. Choose a different record.",true); }
        catch(MySqlException e) { Message($"MySQL error {e.Number}. Refresh and check the database connection.",true); }
        catch(Exception e) { Message(e.Message,true); }
    }

    private void Table(DataGridView grid)
    {
        grid.ReadOnly=true;
        grid.MultiSelect=false;
        grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        grid.AllowUserToAddRows=false;
        grid.AllowUserToDeleteRows=false;
        grid.AllowUserToResizeRows=false;
        grid.RowHeadersVisible=false;
        grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        grid.EnableHeadersVisualStyles=false;
        grid.BorderStyle=BorderStyle.None;
        grid.BackgroundColor=Color.White;
        grid.GridColor=Color.FromArgb(227,234,232);
        grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight=39;
        grid.RowTemplate.Height=37;
        grid.Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
        grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(218,239,232);
        grid.DefaultCellStyle.SelectionForeColor=dark;
        grid.DefaultCellStyle.Padding=new Padding(4,0,2,0);
        grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {
            BackColor=Color.FromArgb(223,232,230),ForeColor=dark,SelectionBackColor=Color.FromArgb(223,232,230),
            SelectionForeColor=dark,Font=new Font("Segoe UI",13.5f,FontStyle.Bold,GraphicsUnit.Pixel),Padding=new Padding(4,0,0,0)};
        grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(248,250,249);
    }

    private static void FormatGrid(DataGridView grid)
    {
        foreach (DataGridViewColumn col in grid.Columns)
        {
            int min=col.Name switch
            {
                "ID" or "Qty" => 42, "Stay" => 46, "Room" => 56, "Ordered" => 123,
                "Arrival" or "Departure" => 101, "Guest" => 99, "Item" => 86, _ => 83
            };
            col.MinimumWidth=min;
            col.FillWeight=min;
            col.SortMode=DataGridViewColumnSortMode.NotSortable;
            if (col.Name is "Rate" or "Total" or "Price" or "Amount")
                col.DefaultCellStyle.Format="N2";
            if (col.Name is "Arrival" or "Departure") col.DefaultCellStyle.Format="dd MMM yyyy";
            if (col.Name=="Ordered") col.DefaultCellStyle.Format="dd MMM yy HH:mm";
        }
    }

    private void Bind(DataTable source,string hint)
    {
        list.DataSource=source;
        FormatGrid(list);
        list.ClearSelection();
        count.Text=source.Rows.Count+(source.Rows.Count==1?" record":" records")+"    /    "+hint;
    }

    private static void ConfigureDate(DateTimePicker value,string key,DateTime initial,int x,int y,int width)
    {
        value.Name=key;
        value.Format=DateTimePickerFormat.Custom;
        value.CustomFormat="dd MMM yyyy";
        value.Value=initial;
        value.SetBounds(x,y,width,30);
    }

    private ComboBox Choice(string name,int y,int w=270)
    {
        var value=new ComboBox { Name=name,DropDownStyle=ComboBoxStyle.DropDownList,
            IntegralHeight=false,DropDownHeight=220,DropDownWidth=305 };
        value.SetBounds(19,y,w,27);
        edit.Controls.Add(value);
        return value;
    }

    private static DataRow Pick(ComboBox box)
    {
        if (box.SelectedItem is not DataRow row) throw new ArgumentException("Select "+box.Name+" first.");
        return row;
    }

    private static void Fill(ComboBox box, IEnumerable<DataRow> rows, Func<DataRow,string> describe)
    {
        box.FormattingEnabled=true;
        box.Format+=(_,e)=> { if(e.ListItem is DataRow row) e.Value=describe(row); };
        foreach (DataRow row in rows) box.Items.Add(row);
        if (box.Items.Count>0) box.SelectedIndex=0;
    }

    private static string StayText(DataRow r) => $"#{r["ID"]}    Room {r["Room"]}   /   {r["Guest"]}";

    private void ShowPage(int page,string? success=null)
    {
        if(drawing) return;
        drawing=true;
        try
        {
            current=page;
            title.Text=pages[page];
            foreach(Button b in nav.Controls.OfType<Button>())
                b.BackColor=b.Name=="page"+page ? accent : dark;
            edit.SuspendLayout();
            edit.AutoScrollPosition=Point.Empty;
            while (edit.Controls.Count>0) edit.Controls[0].Dispose();
            list.CellClick-=SelectRecord;
            list.DataSource=null;
            Message("All amounts are in Pakistani rupees. The desk date controls booking and billing.");
            if (page==0) BookingEditor();
            else if (page<=3) CatalogEditor(page);
            else if (page==4) OrderEditor();
            else CheckoutEditor();
            if(success!=null) Message(success);
        }
        finally {edit.ResumeLayout(true);drawing=false;}
    }

    private int selectedId;
    private void SelectRecord(object? sender,DataGridViewCellEventArgs e)
    {
        if (e.RowIndex<0 || list.Rows[e.RowIndex].DataBoundItem is not DataRowView entry) return;
        selectedId=(int)entry.Row[0];
        edit.Controls["first"]!.Text=entry.Row[1].ToString();
        edit.Controls["second"]!.Text=entry.Row[2].ToString();
        edit.Controls["save"]!.Text="Save changes";
        Message($"Editing record #{selectedId}. Use New to clear this form.");
    }

    private void CatalogEditor(int page)
    {
        selectedId=0;
        string noun=page==1?"guest":page==2?"room":"menu item";
        Bind(page==1?store.Guests():page==2?store.Rooms():store.Menu(),"Select a row to edit");
        list.CellClick+=SelectRecord;
        Heading(page==1?"Guest details":page==2?"Room details":"Menu item");
        Caption(page==1?"Full name":page==2?"Room number":"Item name",57);
        var first=new TextBox { Name="first",MaxLength=page==2?10:100 };
        first.SetBounds(19,84,270,30);edit.Controls.Add(first);
        Caption(page==1?"Phone number":page==2?"Nightly rate (Rs)":"Unit price (Rs)",127);
        var second=new TextBox { Name="second",MaxLength=page==1?20:13 };
        second.SetBounds(19,154,270,30);edit.Controls.Add(second);
        ActionButton(edit,"save","Add "+noun,19,206,270,40,()=>{
            if(string.IsNullOrWhiteSpace(first.Text)||string.IsNullOrWhiteSpace(second.Text))
                throw new ArgumentException("Fill in both fields before saving.");
            decimal amount=0;
            if (page!=1 && !decimal.TryParse(second.Text.Trim(),System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,out amount))
                throw new ArgumentException("Enter an amount like 3000 or 450.50.");
            int id=page switch {
                1=>store.SaveGuest(selectedId,first.Text,second.Text),
                2=>store.SaveRoom(selectedId,first.Text,amount),
                _=>store.SaveItem(selectedId,first.Text,amount) };
            ShowPage(page,$"Saved {noun} #{id}.");
        });
        ActionButton(edit,"new","New",19,257,270,36,()=>ShowPage(page),false);
        LabelOn(edit,page==1?"A billed name stays on the invoice. You can still edit the phone number.":
            "You can edit prices. Add a new record to change a billed room number or an ordered dish name.",
            17,309,271,70,9.5f,false,gray);
    }

    private void BookingEditor()
    {
        Bind(store.Bookings(Day),"Reservations and stays");
        Heading("New booking");
        var guests=Choice("guest",76);
        Caption("Guest",51);
        Fill(guests,store.Guests().AsEnumerable(),r=>$"#{r["ID"]}  {r["Guest"]}  /  {r["Phone"]}");
        Caption("Check-in",115);
        var start=new DateTimePicker();
        // Leave one day for checkout. The final desk date is still usable for billing.
        start.MaxDate=date.MaxDate.Date.AddDays(-1);
        DateTime arrival=Day>start.MaxDate ? start.MaxDate : Day;
        ConfigureDate(start,"arrival",arrival,19,140,270);edit.Controls.Add(start);
        Caption("Check-out",177);
        var end=new DateTimePicker();
        ConfigureDate(end,"departure",arrival.AddDays(1),19,202,270);edit.Controls.Add(end);
        Caption("Available rooms",240);
        var rooms=Choice("room",265);
        rooms.FormattingEnabled=true;
        rooms.Format+=(_,e)=>{if(e.ListItem is DataRow r)e.Value=$"Room {r["Room"]}  /  Rs {r["Rate"]:N2} nightly";};
        var estimate=LabelOn(edit,"",18,304,270,48,10,true,accent);
        void Estimate()
        {
            if (rooms.SelectedItem is DataRow item)
            {
                int nights=(end.Value.Date-start.Value.Date).Days;
                estimate.Text=$"{nights} {(nights==1?"night":"nights")}    /    Rs {nights*(decimal)item["Rate"]:N2}";
            }
        }
        void Availability()
        {
            rooms.Items.Clear();
            if (start.Value.Date>=end.Value.Date) {estimate.Text="Choose a later checkout date.";return;}
            foreach(DataRow row in store.Available(start.Value,end.Value).Rows) rooms.Items.Add(row);
            if (rooms.Items.Count>0) rooms.SelectedIndex=0;
            else estimate.Text="No rooms available for these dates.";
        }
        start.ValueChanged+=(_,_)=>Safe(Availability);
        end.ValueChanged+=(_,_)=>Safe(Availability);
        rooms.SelectedIndexChanged+=(_,_)=>Estimate();
        Availability();
        ActionButton(edit,"reserve","Save booking",19,366,270,42,()=>{
            var room=Pick(rooms);
            int id=store.Reserve((int)Pick(guests)["ID"],(int)room["ID"],start.Value,end.Value,(decimal)room["Rate"]);
            ShowPage(0,$"Booking #{id} saved for room {room["Room"]}.");
        });
        if (arrival!=Day) Message("Last available checkout date. Check-in is set to the previous day.");
        if (guests.Items.Count==0) Message("Add a guest on the Guests page first.");
    }

    private void OrderEditor()
    {
        Bind(store.Orders(),"Order lines and original prices");
        Heading("New food order");
        Caption("Active booking",51);
        var stays=Choice("booking",76);
        Fill(stays,store.Bookings(Day).AsEnumerable().Where(r=>(string)r["State"]=="Active"),StayText);
        Caption("Menu item",112);LabelOn(edit,"Qty",224,112,62,23,9.6f,true,gray);
        var menu=Choice("item",137,197);
        Fill(menu,store.Menu().AsEnumerable(),r=>$"{r["Item"]}  /  Rs {r["Price"]:N2}");
        var qty=new NumericUpDown {Name="quantity",Minimum=1,Maximum=999,Value=1};
        qty.SetBounds(226,137,63,28);edit.Controls.Add(qty);
        var cart=new ListBox {Name="cart",IntegralHeight=false,HorizontalScrollbar=true};
        cart.SetBounds(19,222,270,91);edit.Controls.Add(cart);
        var basket=new Dictionary<int,(int Qty,decimal Price)>();
        int? basketBooking=null;
        int SelectedBooking()
        {
            int id=(int)Pick(stays)["ID"];
            if (basketBooking.HasValue && basketBooking.Value!=id)
                throw new InvalidOperationException("Booking changed. Remove the items before switching guests.");
            return id;
        }
        var sum=LabelOn(edit,"Rs 0.00",17,319,155,33,11,true,accent);
        void DisplayBasket()
        {
            if (basket.Count==0) basketBooking=null;
            stays.Enabled=basket.Count==0;
            cart.Items.Clear();
            foreach (var item in basket)
            {
                var row=menu.Items.Cast<DataRow>().First(r=>(int)r["ID"]==item.Key);
                cart.Items.Add($"{item.Value.Qty} × {row["Item"]}    Rs {item.Value.Qty*item.Value.Price:N2}");
            }
            if(cart.Items.Count>0)cart.SelectedIndex=cart.Items.Count-1;
            sum.Text=$"Rs {basket.Values.Sum(v=>v.Price*v.Qty):N2}";
        }
        ActionButton(edit,"add","Add to order",19,176,270,35,()=>{
            int selected=SelectedBooking();
            DataRow r=Pick(menu);int id=(int)r["ID"];
            int total=checked((int)qty.Value+basket.GetValueOrDefault(id).Qty);
            basketBooking=selected;
            basket[id]=(total,(decimal)r["Price"]);qty.Value=1;DisplayBasket();
        },false);
        ActionButton(edit,"remove","Remove",184,320,105,32,()=>{
            if (cart.SelectedIndex<0)return;
            basket.Remove(basket.Keys.ElementAt(cart.SelectedIndex));DisplayBasket();
        },false);
        ActionButton(edit,"order","Save food order",19,367,270,41,()=>{
            int id=store.PlaceOrder(SelectedBooking(),Day.Add(DateTime.Now.TimeOfDay),basket);
            ShowPage(4,$"Saved order #{id}.");
        });
        if(stays.Items.Count==0)Message("No active stays on this date. Create a booking or choose a date within the stay.");
    }

    private void CheckoutEditor()
    {
        Bind(store.Invoices(),"Invoices and payment status");
        Heading("Guest checkout");
        Caption("Due for checkout",51);
        var stays=Choice("booking",76);
        var breakdown=LabelOn(edit,"",18,112,270,76,11,false,dark);
        var total=LabelOn(edit,"No checkout due",18,191,270,43,13,true,accent);
        decimal expected=0;
        stays.SelectedIndexChanged+=(_,_)=>Safe(()=>{
            var charges=store.Summary((int)Pick(stays)["ID"]);
            expected=charges.Total;
            breakdown.Text=$"Room     Rs {charges.Room:N2}\nFood       Rs {charges.Food:N2}";
            total.Text=$"Total    Rs {expected:N2}";
        });
        Fill(stays,store.Bookings(Day).AsEnumerable().Where(r=>(string)r["State"]=="Due out"),StayText);
        var issue=ActionButton(edit,"invoice","Create invoice",19,245,270,41,()=>{
            int id=store.Checkout((int)Pick(stays)["ID"],Day,expected);
            ShowPage(5,$"Created invoice #{id}. Select the invoice and choose Mark as paid after receiving payment.");
        });
        issue.Enabled=stays.Items.Count>0;
        if(!issue.Enabled) issue.BackColor=pale;
        Caption("Saved invoices",307);
        LabelOn(edit,"Select a row to view the bill or record a payment.",17,330,272,43,9.5f,false,gray);
        ActionButton(edit,"details","View bill",19,384,116,40,()=>{
            if(list.SelectedRows.Count!=1)throw new ArgumentException("Select an invoice first.");
            int id=Convert.ToInt32(list.SelectedRows[0].Cells["ID"].Value);
            using var view=new Form { Text=$"Invoice #{id}",ClientSize=new Size(530,400),
                StartPosition=FormStartPosition.CenterParent,MinimumSize=new Size(395,290),Padding=new Padding(18),
                BackColor=Color.White };
            view.Controls.Add(new TextBox { Multiline=true,ReadOnly=true,Text=store.BillDetails(id),
                Font=new Font("Segoe UI",16,GraphicsUnit.Pixel),Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,
                BorderStyle=BorderStyle.None,BackColor=Color.White,ForeColor=dark,TabStop=false });
            view.ShowDialog(this);
        },false);
        ActionButton(edit,"paid","Mark as paid",144,384,145,40,()=>{
            if(list.SelectedRows.Count!=1)throw new ArgumentException("Select an unpaid invoice first.");
            var r=((DataRowView)list.SelectedRows[0].DataBoundItem!).Row;
            if ((string)r["Payment"]=="Paid") throw new InvalidOperationException("This invoice is already paid.");
            int id=(int)r["ID"];
            if (ConfirmPayment(id,(decimal)r["Total"]))
            {
                store.MarkPaid(id);
                ShowPage(5,$"Payment recorded for invoice #{id}.");
            }
        },false);
        if (stays.Items.Count==0) Message("Set the desk date to the checkout day to issue an invoice. Existing invoices appear on the left.");
    }

    internal Func<int,decimal,bool> ConfirmPayment = (id,amount) =>
        MessageBox.Show($"Record Rs {amount:N2} as received for invoice #{id}?", "Confirm payment",
            MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
}
