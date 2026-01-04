using Microsoft.AspNetCore.Mvc;
using ShopSphereWeb.Models;

namespace ShopSphereWeb.Controllers
{
    public class FirstWebController : Controller
    {
        private readonly ShopWebDbContext _Db;
        public FirstWebController(ShopWebDbContext Db)
        {
            _Db = Db;
        }
        public IActionResult Index()
        {
            var datalist = _Db.Customer.ToList();
            return View(datalist);
        }
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Create(DataModel model)
        {
            _Db.Customer.Add(model);
            _Db.SaveChanges();
            return View();
        }
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var data = _Db.Customer.Where(x =>x.CustId == id).FirstOrDefault();
            return View(data);
        }
        [HttpPost]
        public IActionResult Edit(DataModel model)
        {
 
           var data = _Db.Customer.Where(x => x.CustId == model.CustId).FirstOrDefault();
            if(data != null)
            { 
                data.FName = model.FName;
                data.LName = model.LName;
                data.Email = model.Email;
                data.Phone = model.Phone;
                data.password = model.password;
                data.CNPass = model.CNPass;
                data.Address = model.Address;
                _Db.SaveChanges();
            }
            return View(data);
        }
        public IActionResult Details(int id)
        {
            var data = _Db.Customer.Where(x => x.CustId == id).FirstOrDefault();
            return View(data);
        }
        public IActionResult Delete(int id)
        {
            var ddata = _Db.Customer.Where(x => x.CustId == id).FirstOrDefault();
            if (ddata != null)
            {
                _Db.Customer.Remove(ddata);
                int v = _Db.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}
