using System;
using UnityEngine;

namespace HVACSalesAR.Core
{
    /// <summary>
    /// User session data - persists across scenes
    /// </summary>
    [Serializable]
    public class UserSession
    {
        [SerializeField] private string userId;
        [SerializeField] private string name;
        [SerializeField] private string company;
        [SerializeField] private string email;
        [SerializeField] private DateTime loginTime;

        public string UserId
        {
            get => userId;
            set => userId = value;
        }

        public string Name
        {
            get => name;
            set => name = value;
        }

        public string Company
        {
            get => company;
            set => company = value;
        }

        public string Email
        {
            get => email;
            set => email = value;
        }

        public DateTime LoginTime
        {
            get => loginTime;
            set => loginTime = value;
        }

        /// <summary>
        /// Session duration in minutes
        /// </summary>
        public float SessionDurationMinutes => (float)(DateTime.Now - loginTime).TotalMinutes;

        /// <summary>
        /// Create new user session
        /// </summary>
        public static UserSession Create(string userId, string name, string company, string email = "")
        {
            return new UserSession
            {
                UserId = userId,
                Name = name,
                Company = company,
                Email = email,
                LoginTime = DateTime.Now
            };
        }

        /// <summary>
        /// Validate session data
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(userId) && 
                   !string.IsNullOrEmpty(name) && 
                   !string.IsNullOrEmpty(company);
        }

        public override string ToString()
        {
            return $"User: {name} ({userId}) - {company}";
        }
    }
}

