import type { TeamRole } from '@/types/api'

export interface TeamDto {
  id: string
  name: string
  inviteCode: string | null
  myRole: TeamRole | null
  memberCount: number
  createdAtUtc: string
}

export interface TeamMemberDto {
  userId: string
  displayName: string
  email: string
  role: TeamRole
  joinedAtUtc: string
}

export interface CreateTeamRequest {
  name: string
}

export interface UpdateTeamRequest {
  name: string
}

export interface JoinTeamRequest {
  inviteCode: string
}

export interface AddMemberRequest {
  userId: string
}

export interface TransferOwnershipRequest {
  newOwnerUserId: string
}

export interface InviteCodeResponse {
  inviteCode: string
}