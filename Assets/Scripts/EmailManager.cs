using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using UnityEngine;
using static System.Net.WebRequestMethods;
public class EmailManager : MonoBehaviour
{
    [Header("Email Settings")]
    private string senderEmail = "hangeul4198@gmail.com";
    private string senderPassword = "bqdxheqrnrupjjwd";

    public void SendSecurityReport(string reportText, byte[] chartImage, string receiveEmailAddress)
    {
        // 이메일 형식 검증
        if (!IsValidEmail(receiveEmailAddress))
        {
            Debug.LogError($"❌ 잘못된 이메일 형식: {receiveEmailAddress}");
            return;
        }

        try
        {
            // SSL 인증서 검증 무시 (개발용)
            ServicePointManager.ServerCertificateValidationCallback =
                delegate (object s, X509Certificate certificate, X509Chain chain,
                         SslPolicyErrors sslPolicyErrors) { return true; };

            MailMessage mail = new MailMessage();
            mail.From = new MailAddress(senderEmail);
            mail.To.Add(receiveEmailAddress);
            mail.Subject = $"🔒 보안 사고 보고서 - {DateTime.Now:yyyy-MM-dd HH:mm}";
            mail.IsBodyHtml = true;

            // HTML 본문
            string htmlBody = CreateHtmlBody(reportText);
            mail.Body = htmlBody;

            // 차트 이미지 첨부
            if (chartImage != null && chartImage.Length > 0)
            {
                MemoryStream ms = new MemoryStream(chartImage);
                Attachment attachment = new Attachment(ms, "security_chart.png", "image/png");
                attachment.ContentId = "chart";
                attachment.ContentDisposition.Inline = true;
                mail.Attachments.Add(attachment);
            }

            // SMTP 설정 (Gmail)
            SmtpClient smtpServer = new SmtpClient("smtp.gmail.com");
            smtpServer.Port = 587;
            smtpServer.Credentials = new NetworkCredential(senderEmail, senderPassword);
            smtpServer.EnableSsl = true;

            smtpServer.Send(mail);

            Debug.Log($"✅ 이메일 전송 완료: {receiveEmailAddress}");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ 이메일 전송 실패: {e.Message}\n{e.StackTrace}");
        }
    }

    // 이메일 형식 검증 메서드
    private bool IsValidEmail(string email)
    {
        // null 또는 빈 문자열 체크
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            // 정규식 패턴
            string pattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";

            // 정규식 매칭
            bool isMatch = Regex.IsMatch(email, pattern, RegexOptions.IgnoreCase);

            // 추가 검증: MailAddress 클래스로 확인
            if (isMatch)
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private string CreateHtmlBody(string reportText)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <style>
        body {{
            font-family: 'Malgun Gothic', 'Arial', sans-serif;
            line-height: 1.8;
            color: #333;
            max-width: 900px;
            margin: 0 auto;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background: white;
            padding: 30px;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
        }}
        h1 {{
            color: #c0392b;
            border-bottom: 3px solid #e74c3c;
            padding-bottom: 10px;
        }}
        h2 {{
            color: #2c3e50;
            border-bottom: 2px solid #3498db;
            padding-bottom: 8px;
            margin-top: 30px;
        }}
        pre {{
            background: #f8f9fa;
            padding: 20px;
            border-radius: 5px;
            border-left: 4px solid #3498db;
            white-space: pre-wrap;
            word-wrap: break-word;
            font-size: 14px;
        }}
        .chart-section {{
            margin: 30px 0;
            padding: 20px;
            background: #ecf0f1;
            border-radius: 8px;
            text-align: center;
        }}
        .chart-section h2 {{
            color: #16a085;
            border-bottom: 2px solid #1abc9c;
        }}
        .chart-button {{
            display: inline-block;
            background-color: #2196F3;
            color: white;
            padding: 15px 30px;
            text-decoration: none;
            border-radius: 8px;
            font-weight: bold;
            margin: 20px 0;
            transition: background-color 0.3s ease;
        }}
        .chart-button:hover {{
            background-color: #1976D2;
        }}
        .footer {{
            margin-top: 40px;
            padding-top: 20px;
            border-top: 2px solid #bdc3c7;
            text-align: center;
            color: #7f8c8d;
            font-size: 12px;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <h1>🔒 보안 사고 보고서</h1>
        <p style='color: #7f8c8d;'>생성일시: {DateTime.Now:yyyy년 MM월 dd일 HH시 mm분}</p>
        
        <pre>{reportText}</pre>
        
        <div class='chart-section'>
            <h2>📊 시각화 차트</h2>
            <p>보안 사고 데이터를 한눈에 파악할 수 있는 구글 스프레드 시트 차트입니다.</p>
            <div style='margin: 20px 0;'>
                <a href='https://docs.google.com/spreadsheets/d/e/2PACX-1vS-7HQANbRzXDQBJkZzkpetE6yjxuD-oJ_3H2maEBEdRui9S6souCqyWwVxpZi3L5mBE8BAoYgV9tzx/pubhtml?gid=946654519&single=true'
                   target='_blank' 
                   class='chart-button'>
                    📊 Google Sheets 차트 대시보드 열기
                </a>
            </div>
            <p style='color: #666; font-size: 12px;'>
                * 버튼을 클릭하면 새 창에서 차트가 열립니다.
            </p>
        </div>
        
        <div class='footer'>
            <p>이 보고서는 AI 기반 보안 분석 시스템에서 자동 생성되었습니다.</p>
            <p>문의사항이 있으시면 메일주세요.</p>
        </div>
    </div>
</body>
</html>";
    }
  }