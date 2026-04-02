using System;

namespace Catalyst.Models;

public class Profile
{
    public string ProfileUid { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string PictureFilePath { get; set; } = string.Empty;
}

public class ProfileData
{
    public Profile Profile { get; set; } = new Profile();
    
    // Will hold user preferences, paths, game library serialization, etc.
    // e.g., SaveOptionsViewModel
}
