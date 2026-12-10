using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Filters;

namespace VeterinerTakip.Controllers.Api;

// [ApiController], gövde geçersizse eylem hiç çalışmadan otomatik 400 döner; bu yüzden yetkisi olmayan kullanıcı da
// 403 / 404 yerine 400 alırdı. Bu öznitelik, işaretlenen eylemden o otomatik filtreyi kaldırır. Eylem önce yetkiyi
// kontrol eder (görmediği kayıt 404, yetkisi yoksa 403), ancak ondan sonra ModelState'e bakıp InvalidBody() döner.
[AttributeUsage(AttributeTargets.Method)]
public class AuthorizeBeforeValidationAttribute : Attribute, IActionModelConvention
{
    private const string AutomaticFilterType = "Microsoft.AspNetCore.Mvc.Infrastructure.ModelStateInvalidFilterFactory";

    public void Apply(ActionModel action)
    {
        var removed = 0;
        for (var i = action.Filters.Count - 1; i >= 0; i--)
        {
            if (action.Filters[i] is IFilterFactory factory && factory.GetType().FullName == AutomaticFilterType)
            {
                action.Filters.RemoveAt(i);
                removed++;
            }
        }

        // Çerçeve sürümü değişip filtre bulunamazsa sessizce eski sıraya dönmesin: uygulama açılırken hata versin
        if (removed == 0)
            throw new InvalidOperationException(
                $"{action.Controller.ControllerName}.{action.ActionName}: otomatik model doğrulama filtresi bulunamadı.");
    }
}
