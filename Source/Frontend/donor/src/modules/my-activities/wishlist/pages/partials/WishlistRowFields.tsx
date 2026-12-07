import { Select, TextInput } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import type { WishlistEntry, WishlistGroup } from '../../types/Wishlist.types'
import { DONATE_AS_OPTIONS, groupOptions } from '../../utils/wishlistUtils'
import { DONATE_AS_IDS, WISHLIST_FIELD_LIMITS, WISHLIST_MESSAGES } from '../../validators/Wishlist.validator'

interface WishlistRowFieldProps {
  /** The row key used in the control ids (the wishlist row id). */
  rowId: string
  entry: WishlistEntry
  /** False for a row whose organisation cannot take payments: the controls are disabled. */
  enabled: boolean
  onChange: (patch: Partial<WishlistEntry>) => void
}

/** The Amount of a row (legacy text box of at most 10 characters, two decimals). */
export function WishlistAmountField({ rowId, entry, enabled, onChange }: WishlistRowFieldProps) {
  //#region Render
  return (
    <TextInput
      id={`txtAmount${rowId}`}
      label="Amount"
      hideLabel
      inputFormat="money"
      startSymbol="$"
      maxLength={WISHLIST_FIELD_LIMITS.amountLength}
      placeholder="0.00"
      disabled={!enabled}
      value={entry.amount}
      onChange={(value) => { onChange({ amount: value }) }}
    />
  )
  //#endregion
}

/** Donate As of a row: Individual or Group (a change to Individual clears the group). */
export function WishlistDonateAsField({ rowId, entry, enabled, onChange }: WishlistRowFieldProps) {
  //#region Render
  return (
    <Select
      id={`ddlDonateAs${rowId}`}
      label="Donate As"
      hideLabel
      compact
      options={DONATE_AS_OPTIONS}
      searchable={false}
      clearable={false}
      disabled={!enabled}
      value={entry.donorTypeId}
      onChange={(value) => { onChange({ donorTypeId: value ?? '', groupId: '' }) }}
    />
  )
  //#endregion
}

/** The Group of a row: one of the caller's joined groups, enabled for Donate As Group (legacy "You do not have any groups." without one). */
export function WishlistGroupField({ rowId, entry, enabled, groups, onChange }: WishlistRowFieldProps & { groups: readonly WishlistGroup[] }) {
  //#region Render
  if (groups.length === 0) return <Text tone="muted" size="xs">{WISHLIST_MESSAGES.noGroups}</Text>
  return (
    <Select
      id={`ddlGroup${rowId}`}
      label="Group"
      hideLabel
      compact
      placeholder="Select group"
      options={groupOptions(groups)}
      disabled={!enabled || entry.donorTypeId !== DONATE_AS_IDS.group}
      required={entry.donorTypeId === DONATE_AS_IDS.group}
      value={entry.groupId}
      onChange={(value) => { onChange({ groupId: value ?? '' }) }}
    />
  )
  //#endregion
}
