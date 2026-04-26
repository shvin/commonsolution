using ExpenseTracker.Models;
using System.Collections.Generic;
using System.Linq;

namespace ExpenseTracker.Services
{
    public class ExpenseService
    {
        private readonly List<Expense> _expenses = new();

        public List<Expense> GetExpenses() => _expenses;

        public void AddExpense(Expense expense)
        {
            expense.Id = _expenses.Count + 1;
            _expenses.Add(expense);
        }

        public void RemoveExpense(int id)
        {
            var expense = _expenses.FirstOrDefault(e => e.Id == id);
            if (expense != null) _expenses.Remove(expense);
        }
    }
}
