using System.Data;
using System.Reflection;
using MySqlConnector;

namespace HotelRestaurant;

// Only for an isolated uet_desk_qa_ database with the original fictional seed.
internal class WorkflowTests
{
    private readonly HotelStore store;
    private readonly MainForm form;
    private int passed;

    public WorkflowTests(HotelStore store)
    {
        this.store=store;
        form=new MainForm(store);
        form.StartPosition=FormStartPosition.Manual;
        form.Location=new Point(-5500,0);
        form.ShowInTaskbar=false;
    }

    private T Field<T>(string key) where T : Control => (T)form.Controls.Find(key,true).Single();
    private string Status => Field<Label>("status").Text;

    private void Click(string key)
    {
        Field<Button>(key).PerformClick();
        Application.DoEvents();
    }

    private void Check(bool ok,string test)
    {
        if(!ok) throw new InvalidOperationException(test+" failed. "+Status);
        Console.WriteLine("PASS "+test);
        passed++;
    }

    private void Rejected<T>(Action task,string test) where T:Exception
    {
        try { task(); } catch(T) { Check(true,test);return; }
        throw new InvalidOperationException(test+" should have been rejected.");
    }

    private void SelectRow(int id,bool edit=false)
    {
        var grid=Field<DataGridView>("records");
        DataGridViewRow row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(int)r.Cells[0].Value! == id);
        row.Selected=true;
        if(edit) typeof(DataGridView).GetMethod("OnCellClick",BindingFlags.NonPublic|BindingFlags.Instance,
            new Type[]{typeof(DataGridViewCellEventArgs)})!.Invoke(grid,new object[]{new DataGridViewCellEventArgs(1,row.Index)});
    }

    private void SelectOption(string key,int id)
    {
        var box=Field<ComboBox>(key);
        box.SelectedItem=box.Items.Cast<DataRow>().Single(r=>(int)r["ID"]==id);
    }

    private void Save(string a,string b)
    {
        Field<TextBox>("first").Text=a;
        Field<TextBox>("second").Text=b;
        Click("save");
    }

    public void Run()
    {
        using var window=form;
        form.Show();
        Application.DoEvents();
        var start=new DateTime(2027,2,12);
        var end=start.AddDays(2);
        Field<DateTimePicker>("day").Value=start;
        Click("page1");
        Save("","123");
        Check(Status.Contains("both fields"),"Guest name required");
        Save("Ayesha Test","abc");
        Check(Status.Contains("phone number"),"Reject invalid phone");
        Save("O'Neil Test","03000000000");
        int guest=(int)store.Guests().Rows[0][0];
        Check((string)store.Guests().Rows[0][1]=="O'Neil Test","Save guest with apostrophe");
        SelectRow(guest,true);
        Save("Ayesha Test","01000000000");
        Check((string)store.Guests().Rows[0][2]=="01000000000","Edit guest and preserve leading zero");
        Click("page2");
        Save("104","900");
        Check(Status.Contains("already exists"),"Reject duplicate room");
        Save("QA12","-7");
        Check(Status.Contains("amount"),"Reject negative price");
        Save("QA12","2300");
        int room=(int)store.Rooms().AsEnumerable().Single(r=>(string)r[1]=="QA12")[0];
        Check(room>0,"Save room");
        SelectRow(room,true);
        Save("QA12","2500");
        Check(store.Rooms().AsEnumerable().Any(r=>(int)r[0]==room && (decimal)r[2]==2500),"Edit room");
        Click("page3");
        Save("Tea","0.001");
        Check(Status.Contains("decimal"),"Reject excessive price precision");
        Save("Tea","90");
        int tea=(int)store.Menu().AsEnumerable().Single(r=>(string)r[1]=="Tea")[0];
        Check(tea>0,"Save menu item");
        SelectRow(tea,true);
        Save("Tea","100.25");
        Check(store.Menu().AsEnumerable().Any(r=>(int)r[0]==tea && (decimal)r[2]==100.25m),"Edit menu item");
        Click("page0");
        Field<DateTimePicker>("departure").Value=start;
        Check(Field<ComboBox>("room").Items.Count==0,"No rooms offered for zero nights");
        Field<DateTimePicker>("departure").Value=end;
        SelectOption("guest",guest);
        SelectOption("room",room);
        Click("reserve");
        var row=store.Bookings(start).Rows[0];
        int stay=(int)row[0];
        Check((string)row["Guest"]=="Ayesha Test" && (string)row["Room"]=="QA12","Save reservation");
        Check(!store.Available(start,end).AsEnumerable().Any(r=>(int)r[0]==room),"Overlapping room excluded");
        Check(store.Available(end,end.AddDays(1)).AsEnumerable().Any(r=>(int)r[0]==room),"Adjacent stay allowed");
        Rejected<InvalidOperationException>(()=>store.Reserve(guest,room,start,end,2500),"Overlap rechecked on save");
        Rejected<InvalidOperationException>(()=>store.Reserve(guest,room,end,end.AddDays(1),1),"Changed rate requires review");

        Click("page4");
        SelectOption("booking",stay);
        Click("order");
        Check(Status.Contains("menu item"),"Reject empty order");
        SelectOption("item",tea);
        Click("add"); Click("remove");
        Check(Field<ListBox>("cart").Items.Count==0,"Remove unsaved item");
        Click("add"); Click("add");
        SelectOption("item",11);
        Click("add");
        Check(Field<ListBox>("cart").Items.Count==2,"Merge repeated item");
        Click("order");
        Check(store.Orders().AsEnumerable().Count(r=>(int)r["Stay"]==stay)==2,"Persist both order lines");
        var one=new Dictionary<int,(int Qty,decimal Price)>{{tea,(1,100.25m)}};
        Rejected<InvalidOperationException>(()=>store.PlaceOrder(stay,end,one),"No food on departure day");
        Rejected<InvalidOperationException>(()=>store.PlaceOrder(stay,start.AddDays(-1),one),"No food before arrival");
        Rejected<ArgumentOutOfRangeException>(()=>store.PlaceOrder(stay,start,new(){{tea,(0,100.25m)}}),"Reject zero quantity");
        int id=store.PlaceOrder(stay,start.AddDays(1),one);
        Check(id>0 && store.Orders().AsEnumerable().Count(r=>(int)r["Stay"]==stay)==3,"Second order stored");
        store.SaveRoom(room,"QA12",3000);
        store.SaveItem(tea,"Tea",250);
        Rejected<InvalidOperationException>(()=>store.PlaceOrder(stay,start,one),"Changed menu price rejected");
        var totals=store.Summary(stay);
        Check(totals.Room==5000m && totals.Food==750.75m && totals.Total==5750.75m,"Original room and menu prices preserved");
        Rejected<InvalidOperationException>(()=>store.Checkout(stay,start,totals.Total),"Early checkout rejected");
        Rejected<InvalidOperationException>(()=>store.Checkout(stay,end,0),"Changed bill requires review");
        Field<DateTimePicker>("day").Value=end;
        Click("page5");
        SelectOption("booking",stay);
        Click("invoice");
        var invoice=store.Invoices().Rows[0];
        int bill=(int)invoice[0];
        Check((int)invoice["Stay"]==stay && (decimal)invoice["Total"]==5750.75m && (string)invoice["Payment"]=="Unpaid","Issue combined invoice");
        Rejected<InvalidOperationException>(()=>store.Checkout(stay,end,totals.Total),"Duplicate invoice rejected");
        Rejected<InvalidOperationException>(()=>store.PlaceOrder(stay,start,new(){{tea,(1,250)}}),"Reject backdated food after checkout");
        SelectRow(bill);
        form.ConfirmPayment=(_,_)=>false;
        Click("paid");
        Check((string)store.Invoices().Rows[0]["Payment"]=="Unpaid","Cancel payment leaves invoice unchanged");
        form.ConfirmPayment=(_,_)=>true;
        Click("paid");
        Check((string)store.Invoices().Rows[0]["Payment"]=="Paid","Mark invoice paid");
        string receipt=store.BillDetails(bill);
        Check(receipt.Contains("5,750.75") && receipt.Contains("750.75") && receipt.Contains("Paid") &&
            receipt.Contains("100.25") && receipt.Contains("2,500.00"),"Bill shows original prices after edits");
        Rejected<InvalidOperationException>(()=>store.MarkPaid(bill),"Reject duplicate payment");
        var next=store.Reserve(guest,room,end,end.AddDays(1),3000);
        store.Checkout(next,end.AddDays(1),3000);
        Check((decimal)store.Invoices().Rows[0]["Total"]==3000m,"Room-only checkout");
        Check(store.Summary(31).Total==7000m,"Original sample bill unchanged");
        Check(store.BillDetails(70).Contains("7,000.00"),"Read original saved invoice");
        int high=store.SaveRoom(0,"HIGH",99999999.99m);
        Rejected<InvalidOperationException>(()=>store.Reserve(guest,high,start,end,99999999.99m),"Prevent unbillable stay");
        int highStay=store.Reserve(guest,high,start,start.AddDays(1),99999999.99m);
        Rejected<InvalidOperationException>(()=>store.PlaceOrder(highStay,start,new(){{tea,(1,250)}}),"Prevent unbillable order");
        Check(store.Summary(highStay).Food==0,"Failed order fully rolled back");
        // A pending order must stay with its original guest.
        var day=Field<DateTimePicker>("day");
        day.Value=start.AddMonths(1);
        var last=day.Value.AddDays(1);
        int other=store.SaveGuest(0,"Second guest","020");
        int a=store.Reserve(guest,7,day.Value,last,3000);
        int b=store.Reserve(other,8,day.Value,last,3500);
        Click("page4");
        SelectOption("booking",a);
        SelectOption("item",11);
        Click("add");
        Check(!Field<ComboBox>("booking").Enabled,"Lock booking while food is pending");
        SelectOption("booking",b); // Simulate a change even with the selector disabled.
        Click("order");
        Check(Status.Contains("Booking changed") && store.Summary(a).Food==0 && store.Summary(b).Food==0,
            "Reject changed booking without charging either guest");
        SelectOption("booking",a);
        Click("order");
        Check(store.Summary(a).Food==450 && store.Summary(b).Food==0,"Charge only the chosen stay");
        Check(Field<ComboBox>("booking").Enabled,"Unlock after saving");
        SelectOption("booking",a);
        SelectOption("item",11);
        Click("add");
        SelectOption("item",12);
        Click("add");
        Click("remove");
        Check(!Field<ComboBox>("booking").Enabled,"Keep locked until the last line is removed");
        Click("remove");
        Check(Field<ComboBox>("booking").Enabled,"Unlock empty basket");
        SelectOption("booking",b);
        SelectOption("item",12);
        Click("add");
        Click("order");
        Check(store.Summary(a).Food==450 && store.Summary(b).Food==100,"New basket can use a different stay");

        string original=store.BillDetails(70);
        Rejected<InvalidOperationException>(()=>store.SaveItem(11,"Replacement dish",490),"Keep ordered dish name");
        Rejected<InvalidOperationException>(()=>store.SaveRoom(7,"104B",3200),"Keep billed room number");
        Rejected<InvalidOperationException>(()=>store.SaveGuest(5,"Edited guest","12345"),"Keep billed guest name");
        store.SaveItem(11,"Meal",490);
        store.SaveRoom(7,"104",3200);
        store.SaveGuest(5,"Demo Guest","12345");
        Check(store.BillDetails(70)==original,"Reopened invoice matches after phone and price edits");
        Check(store.Menu().AsEnumerable().Any(r=>(int)r[0]==11 && (decimal)r[2]==490)
            && store.Rooms().AsEnumerable().Any(r=>(int)r[0]==7 && (decimal)r[2]==3200)
            && store.Guests().AsEnumerable().Any(r=>(int)r[0]==5 && (string)r[2]=="12345"),
            "Phone and price changes still save");
        Click("page0");
        day.Value=day.MaxDate;
        Check(Field<DateTimePicker>("arrival").Value.Date==day.MaxDate.Date.AddDays(-1)
            && Field<DateTimePicker>("departure").Value.Date==day.MaxDate.Date
            && Field<ComboBox>("room").Items.Count>0,"Last desk date has a valid overnight stay");
        day.Value=start;
        Check(Field<DateTimePicker>("arrival").Value.Date==start && Field<ComboBox>("room").Items.Count>0,
            "Return to ordinary dates");
        Console.WriteLine($"{passed} workflow checks passed");
        form.Close();
    }
}
