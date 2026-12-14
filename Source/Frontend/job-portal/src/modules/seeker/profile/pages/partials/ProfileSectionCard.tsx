import type { ReactNode } from 'react'
import { Pencil } from '@app/components/icons/fontAwesome'
import { Button, Icon, SecondaryCard } from '@app/components/ui'

export interface ProfileSectionCardProps {
  /** The stem of the ids (`Experience`: `cardProfileExperience`, `btnEditProfileExperience`). */
  name: string
  title: string
  description?: string
  /** Another section is being edited: Edit waits until it is saved or canceled. */
  locked: boolean
  onEdit: () => void
  children: ReactNode
}

/** The read view of one My Profile section: its card with an Edit button that opens the section's own form. */
export function ProfileSectionCard({ name, title, description, locked, onEdit, children }: ProfileSectionCardProps) {
  //#region Render
  return (
    <SecondaryCard
      id={`cardProfile${name}`}
      title={title}
      description={description}
      actions={<Button id={`btnEditProfile${name}`} variant="outline" size="sm" startIcon={<Icon as={Pencil} />} disabled={locked} onClick={onEdit}>Edit</Button>}
    >
      {children}
    </SecondaryCard>
  )
  //#endregion
}
