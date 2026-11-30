import type { ReactNode } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { Button, Icon, Modal } from '@app/components/ui'

export interface FormationDialogProps {
  id: string
  formId: string
  open: boolean
  title: string
  description?: string
  saving: boolean
  /** Save stays disabled while a required check fails. */
  saveDisabled?: boolean
  saveLabel?: string
  size?: 'md' | 'lg' | 'xl'
  onClose: () => void
  children: ReactNode
}

/** A dialog of the Formation page: its form, then Save (or a domain action) and Cancel in the footer (rule F-21). */
export function FormationDialog({ id, formId, open, title, description, saving, saveDisabled, saveLabel = 'Save', size = 'md', onClose, children }: FormationDialogProps) {
  //#region Render
  return (
    <Modal
      id={id}
      open={open}
      onClose={onClose}
      title={title}
      description={description}
      size={size}
      footer={(
        <>
          <Button id={`${id}Save`} type="submit" form={formId} startIcon={<Icon as={Save} />} loading={saving} disabled={saveDisabled}>{saveLabel}</Button>
          <Button id={`${id}Cancel`} variant="outline" startIcon={<Icon as={X} />} disabled={saving} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      {children}
    </Modal>
  )
  //#endregion
}
