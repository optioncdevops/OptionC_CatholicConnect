import { X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import type { DataRequestCategory } from '../../types/DataRequest.types'
import { acceptedText } from '../../utils/dataRequestUtils'

interface CategoryViewModalProps {
  /** The category to show, or `null` while the dialog is closed. */
  category: DataRequestCategory | null
  onClose: () => void
}

/** A read-only view of one category: its name, its counts and its rich-text description. */
export function CategoryViewModal({ category, onClose }: CategoryViewModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgViewCategory"
      open={category !== null}
      onClose={onClose}
      title="Category Details"
      size="lg"
      footer={<Button id="btnCloseCategory" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <Stack gap={4}>
        <Grid cols={3}>
          <Fact id="txtViewCategoryName" label="Category Name" value={category?.name} />
          <Fact id="txtViewCategoryRequests" label="Active Requests" value={String(category?.activeRequests ?? 0)} />
          <Fact id="txtViewCategorySubmissions" label="Accepted Submissions" value={category ? acceptedText(category) : ''} />
        </Grid>
        <Fact id="txtViewCategoryDescription" label="Description" value={category?.description} />
      </Stack>
    </Modal>
  )
  //#endregion
}
