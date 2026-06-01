using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.ComponentModel;
using Microsoft.Win32;

namespace TrueWork
{
  internal class Program
  {
    static double work_session; // Время работы таймера
    static double warn_time; // Время до предупреждения
    static byte session;
    static bool repeat;
    static short sec = 1000; // 1 секунда
    static bool wasWarn = false; // Было ли показано уведомление
    static object warnLock = new object(); // Объект для блокировки ресурса в потоке
    // Импорт внешней функции Виндовс
    [DllImport("user32.dll")] 
    public static extern bool LockWorkStation();
    [DllImport("user32.dll")]
    public static extern int SendMessage(int hWnd, int hMsg, int wParam, int lParam);

    private const int WM_SYSCOMMAND = 0x0112;
    private const int SC_MONITORPOWER = 0xF170;
    private const int MONITOR_OFF = 2;


    static void Main(string[] args) // dotnet run - запустить
    {
      Console.ForegroundColor = ConsoleColor.DarkGreen;
      Console.WriteLine("=====TrueWork=====");
      Console.ResetColor();
      Console.WriteLine("Давайте обеспечим здоровое и правильное времяпровождение за компьютером");
      Console.Write("Через сколько по времени вы хотите сделать перерыв? Введите ответ в минутах: ");
      Console.ForegroundColor = ConsoleColor.Green;
      try {
      session = Convert.ToByte(Console.ReadLine()); // Время до блокировки
      } catch
      {
        Console.ResetColor();
        Console.WriteLine("Очевидно вы ввели не число. Ввод поддерживает цифры от 0 до 9");
      }
      Console.ResetColor();

      Console.Write("Хотите ли вы заново запускать таймер, после перерыва? Введите да или нет: ");
      Console.ForegroundColor = ConsoleColor.Green;
      try {
        string requirement = Console.ReadLine();
        if (requirement == null) requirement = "";
        if ((requirement.ToLower() == "да") || (requirement.ToLower() == "y")) repeat = true;
      } catch
      {
        Console.ResetColor();
        Console.WriteLine("Возможно вы ничего не ввели в качестве отвтета. Автоматический повтор таймера после его завершения будет отменён");
      }
      Console.ResetColor();

      if (((session < 3) || (session > 90)))
      {
        Console.WriteLine("Некорректно задано время. Оно не должно превышать 90 минут и быть меньше 5 минут\nПерезапустите программу и попробуйте ещё раз");
        return;
      }
      else
      {
        work_session = session * 60 * sec; // Время работы таймера в милисекундах
        warn_time = work_session - 2 * 60 * sec; // Время через которое нужно выдать предупреждение в милисекундах
        StartTimer();
        SystemEvents.SessionSwitch += (object sender, SessionSwitchEventArgs e) =>
        {
          if (e.Reason == SessionSwitchReason.SessionUnlock)
          {
            if (repeat) 
            {
            Console.WriteLine("\nНадеемся, что вы хорошо отдохнули\nЗапускаем новую сессию");
            StartTimer();
            } else
            {
              Console.WriteLine("\nТак как вы запретили повторно запускать таймер или ввели некорректный ответ на первоначальный вопрос, программа автоматически завершается./nХорошего дня!");
              Environment.Exit(0);
            }
          }
        };
      }
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Нажмите Enter для выхода");
    Console.ResetColor();
    Console.ReadLine(); // Гарантия беспрерывной работы
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("Вы прервали процесс выполнения. Таймер больше не сработает");
    Console.ResetColor();
    Environment.Exit(0);
    }

    private static void StartTimer()
    {
      System.Timers.Timer timer = new System.Timers.Timer(sec); // Создание таймера
      DateTime start_time = DateTime.Now; // Время начала операции
      timer.AutoReset = true; // Повторение каждую секунду
      timer.Elapsed += (sender, e) => {
          double elapsed = (DateTime.Now - start_time).TotalMilliseconds;
          //Console.WriteLine($"LOG: секунда {elapsed / 1000}");
          lock (warnLock) { // Блокировка потока и вывод уведомления
              if ((elapsed >= warn_time) && (!wasWarn)) {
                  Console.ForegroundColor = ConsoleColor.Yellow;
                  Console.WriteLine("Не утомились ещё? Перерыв состоится через 2 минуты!\nНе забудьте сохранить важные данные");
                  showWarn("Скоро перерыв. Сохраните данные!");
                  Console.ResetColor();
                  wasWarn = true; // Заблокировать показ уведомления
              }
          } 
          if (elapsed >= work_session) { // Блокировка экрана
              Console.ForegroundColor = ConsoleColor.Red;
              Console.WriteLine("Пора делать перерыв! Блокируем экран!");
              Console.ResetColor();
              LockWorkStation(); // Блокировка экрана

              timer.Stop(); // Остановка таймера
              wasWarn = false;
              System.Threading.Thread.Sleep(sec / 2);
              SendMessage(-1, WM_SYSCOMMAND, SC_MONITORPOWER, MONITOR_OFF);
          }
      };
      timer.Start(); // Старт таймера
      Console.WriteLine("\nОтлично! Экран заблокируется через " + session + " минут");
    }

    private static void showWarn(string message) // Вывод предупреждения по тексту
    {
      MessageBox.Show(
        message,
        "Таймер до перерыва",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning,
        MessageBoxDefaultButton.Button1,
        MessageBoxOptions.DefaultDesktopOnly
        );
        System.Media.SystemSounds.Exclamation.Play(); // Звук предупреждения Виндовс
    }
  }
}
