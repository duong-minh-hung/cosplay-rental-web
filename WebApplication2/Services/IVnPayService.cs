using WebApplication2.Models;
using WebApplication2.Models.VNPay;

namespace WebApplication2.Services
{
    public interface IVNPayServices
    {
        string CreatePaymentUrl(PaymentInformationModel model, HttpContext context);

        PaymentResponseModel PaymentExecute(IQueryCollection collections);

    }

}
