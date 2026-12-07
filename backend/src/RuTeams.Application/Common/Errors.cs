namespace RuTeams.Application.Common;

public static class Errors
{
    public static Error InvalidCredentials() => new("InvalidCredentials", "Invalid email or password.", ErrorType.Unauthorized);
    public static Error EmailAlreadyRegistered() => new("EmailAlreadyRegistered", "A user with this email already exists.", ErrorType.Conflict);
    public static Error UserNotFound() => new("UserNotFound", "User not found.", ErrorType.NotFound);
    public static Error TeamNotFound() => new("TeamNotFound", "Team not found.", ErrorType.NotFound);
    public static Error ChannelNotFound() => new("ChannelNotFound", "Channel not found.", ErrorType.NotFound);
    public static Error PostNotFound() => new("PostNotFound", "Post not found.", ErrorType.NotFound);
    public static Error AssignmentNotFound() => new("AssignmentNotFound", "Assignment not found.", ErrorType.NotFound);
    public static Error CommentNotFound() => new("CommentNotFound", "Comment not found.", ErrorType.NotFound);
    public static Error SubmissionNotFound() => new("SubmissionNotFound", "Submission not found.", ErrorType.NotFound);
    public static Error FileNotFound() => new("FileNotFound", "File not found.", ErrorType.NotFound);
    public static Error NotTeamMember() => new("NotTeamMember", "You are not a member of this team.", ErrorType.Forbidden);
    public static Error NotTeamOwner() => new("NotTeamOwner", "Only the team owner can perform this action.", ErrorType.Forbidden);
    public static Error Forbidden() => new("Forbidden", "You do not have permission to perform this action.", ErrorType.Forbidden);
    public static Error Unauthorized() => new("Unauthorized", "Authentication is required.", ErrorType.Unauthorized);
    public static Error AlreadyMember() => new("AlreadyMember", "The user is already a team member.", ErrorType.Conflict);
    public static Error OwnerAlreadyAssigned() => new("OwnerAlreadyAssigned", "The team already has an owner.", ErrorType.Conflict);
    public static Error CannotRemoveOwner() => new("CannotRemoveOwner", "The team owner cannot be removed without transferring ownership.", ErrorType.Conflict);
    public static Error CannotRemoveSelf() => new("CannotRemoveSelf", "You cannot remove yourself from the team.", ErrorType.Conflict);
    public static Error CannotChangeOwnRole() => new("CannotChangeOwnRole", "You cannot change your own role.", ErrorType.Forbidden);
    public static Error CannotDemoteLastAdmin() => new("CannotDemoteLastAdmin", "The last administrator cannot be demoted.", ErrorType.Conflict);
    public static Error CannotGradeOwnSubmission() => new("CannotGradeOwnSubmission", "You cannot grade your own submission.", ErrorType.Forbidden);
    public static Error TeamMemberNotFound() => new("TeamMemberNotFound", "Team member not found.", ErrorType.NotFound);
    public static Error InvalidStatusTransition() => new("InvalidStatusTransition", "The submission cannot change to this status.", ErrorType.Conflict);
    public static Error InviteCodeInvalid() => new("InviteCodeInvalid", "The invite code is invalid.", ErrorType.NotFound);
    public static Error InviteCodeGenerationFailed() => new("InviteCodeGenerationFailed", "Could not generate a unique invite code.", ErrorType.Conflict);
    public static Error ChannelNameTaken() => new("ChannelNameTaken", "A channel with this name already exists in the team.", ErrorType.Conflict);
    public static Error FileTooLarge() => new("FileTooLarge", "File exceeds the 10 MB limit.", ErrorType.Validation);
    public static Error FileTypeNotAllowed() => new("FileTypeNotAllowed", "This file type is not allowed.", ErrorType.Validation);
    public static Error FileNotOwned() => new("FileNotOwned", "You can only attach files you uploaded.", ErrorType.Forbidden);
    public static Error FileAlreadyAttached() => new("FileAlreadyAttached", "The file is already attached to another item.", ErrorType.Conflict);
    public static Error TooManyAttachments() => new("TooManyAttachments", "At most 10 files can be attached.", ErrorType.Conflict);
    public static Error InvalidFileIds() => new("InvalidFileIds", "One or more files do not exist.", ErrorType.Validation);
}