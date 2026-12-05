using System;

namespace LibraryServer
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }

        public string[] ToRow() { return new[] { Id.ToString(), Login, FullName, Role }; }
    }

    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Genre { get; set; }
        public int Year { get; set; }
        public string Isbn { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }

        public string[] ToRow()
        {
            return new[] { Id.ToString(), Title, Author, Genre, Year.ToString(), Isbn,
                           TotalCopies.ToString(), AvailableCopies.ToString() };
        }
    }

    public class Order
    {
        public int Id { get; set; }
        public string ReaderName { get; set; }
        public string BookTitle { get; set; }
        public string Author { get; set; }
        public string OrderDate { get; set; }
        public string DueDate { get; set; }
        public string Status { get; set; }

        public string[] ToRow()
        {
            return new[] { Id.ToString(), ReaderName, BookTitle, Author,
                           OrderDate, DueDate, Status };
        }
    }

    public static class OrderStatus
    {
        public const string Active = "Активне";
        public const string Cancelled = "Скасоване";
        public const string Returned = "Повернене";
    }
}
