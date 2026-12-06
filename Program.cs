using AtfLogBook.Models;
using AtfLogBook.Services.Json;

var builder = WebApplication.CreateBuilder(args);

LogBookRow.ImporterName = builder.Configuration["ImporterName"] ?? "Harbor Imports LLC";

builder.Services.AddRazorPages();
builder.Services.AddJsonContextStore(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.Run();
