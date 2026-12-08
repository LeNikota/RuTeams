import type { CommentDto } from '@/types/comment'
import type { PostDto } from '@/types/post'
import type { SubmissionDto } from '@/types/submission'
import type { TeamDto, TeamMemberDto } from '@/types/team'
import type { UserDto } from '@/types/auth'

export function isAdmin(user: UserDto | null): boolean {
  return user?.role === 'Admin'
}

export function isTeamOwner(team: TeamDto | null): boolean {
  return team?.myRole === 'Owner'
}

export function canManageTeam(team: TeamDto | null, user: UserDto | null): boolean {
  return isAdmin(user) || isTeamOwner(team)
}

export function canManageMembers(team: TeamDto | null, user: UserDto | null): boolean {
  return canManageTeam(team, user)
}

export function canManageChannels(team: TeamDto | null, user: UserDto | null): boolean {
  return canManageTeam(team, user)
}

export function canManageAssignments(team: TeamDto | null, user: UserDto | null): boolean {
  return canManageTeam(team, user)
}

export function canReviewSubmissions(team: TeamDto | null, user: UserDto | null): boolean {
  return canManageTeam(team, user)
}

function isAuthor(authorId: string, user: UserDto | null): boolean {
  return user !== null && authorId === user.id
}

export function canEditPost(post: PostDto, user: UserDto | null, team: TeamDto | null): boolean {
  return canManageTeam(team, user) || isAuthor(post.author.id, user)
}

export function canEditComment(
  comment: CommentDto,
  user: UserDto | null,
  team: TeamDto | null,
): boolean {
  return canManageTeam(team, user) || isAuthor(comment.author.id, user)
}

export function canGradeSubmission(
  submission: SubmissionDto,
  user: UserDto | null,
  team: TeamDto | null,
): boolean {
  if (!canReviewSubmissions(team, user)) return false
  return isAdmin(user) || !isAuthor(submission.student.id, user)
}

export function canRemoveMember(
  member: TeamMemberDto,
  team: TeamDto | null,
  user: UserDto | null,
): boolean {
  if (!canManageMembers(team, user)) return false
  if (isAuthor(member.userId, user)) return false
  if (member.role === 'Owner' && !isAdmin(user)) return false
  return true
}