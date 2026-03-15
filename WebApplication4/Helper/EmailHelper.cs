using MailKit.Net.Smtp;
using MimeKit;

namespace WebApplication4.Helper
{
    public class EmailHelper
    {
        private async Task<bool> SendEmailAsync(MimeMessage message)
        {
            using (var client = new SmtpClient())
            {
                await client.ConnectAsync("smtp.gmail.com", 587, false);
                await client.AuthenticateAsync("iresetnik489@gmail.com", "exqigxukitfdclhm");

                try
        {
                    await client.SendAsync(message);
                    return true;
                }
                catch (Exception)
                {
                }
                finally
                {
                    await client.DisconnectAsync(true);
                }
            }
            return false;
        }
        public async Task<bool> SendEmailRegistrationConfirm(string userEmail, string link)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("WebApplication1 Project", "iresetnik489@gmail.com"));
            message.To.Add(new MailboxAddress(name: userEmail, address: userEmail));
            message.Subject = "Confirmation of registration on the WebApplication1 website";
            message.Body = new TextPart("html")
            {
                Text = link,
            };
            return await SendEmailAsync(message);
        }
        public async Task<bool> SendEmailPasswordReset(string userEmail, string link)
        {
            var message = new MimeMessage();
            //от кого отправляем и заголовок
            message.From.Add(new MailboxAddress("WebApplication1 Project", "enykoruna1@gmail.com"));
            //кому отправляем
            message.To.Add(new MailboxAddress("Имя Человека", userEmail));
            //тема письма
            message.Subject = "Сброс пароля на сайте WebApplication1";
            //тело письма
            message.Body = new TextPart("html")
            {
                Text = link,
            };
            return await SendEmailAsync(message);
        }
    }
}
