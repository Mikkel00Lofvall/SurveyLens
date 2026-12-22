using SurveyLens.Models;
using System;
using System.Collections.Generic;
namespace SurveyLens.Models
{
    public class AskedQuestion
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Text { get; set; } = string.Empty;
        public List<Answer> PossibleAnswers { get; set; } = new();
        public bool AllowMultipleAnswers { get; set; }
        public bool AllowOtherAnswer { get; set; }   // new

        // Respondents who give one of these answers are outside the survey's target group
        // (e.g. "No" to "Are you a student at the school?"), so their data is not wanted
        public List<string> OutOfScopeAnswers { get; set; } = new();

        // Answers that rule out answers to other questions
        public List<AnswerConflict> Conflicts { get; set; } = new();

        public void AddAnswer(Answer answer)
        {
            PossibleAnswers.Add(answer);
        }

        public void RemoveAnswer(Answer answer)
        {
            PossibleAnswers.Remove(answer);
        }

        public void ClearAnswers()
        {
            PossibleAnswers.Clear();
        }

        public void SetAllowMultipleAnswers(bool allow)
        {
            AllowMultipleAnswers = allow;
        }
        public void SetAllowOtherAnswer(bool allow)
        {
            AllowOtherAnswer = allow;
        }
    }
}