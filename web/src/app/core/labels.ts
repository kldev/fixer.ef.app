import { Pipe, PipeTransform } from '@angular/core';
import { MaintenancePriority, MaintenanceStatus, UserRole } from '../api/model';

export const statuses = Object.values(MaintenanceStatus);
export const priorities = Object.values(MaintenancePriority);

const statusClass: Record<MaintenanceStatus, string> = {
  New: 'label-info',
  Assigned: 'label-purple',
  InProgress: 'label-blue',
  Completed: 'label-success',
  Closed: '',
  Reopened: 'label-warning',
  Cancelled: '',
};

const priorityClass: Record<MaintenancePriority, string> = {
  Low: '',
  Medium: 'label-info',
  High: 'label-warning',
  Urgent: 'label-danger',
};

const roleNames: Record<UserRole, string> = {
  Admin: 'Platform admin',
  CompanyAdmin: 'Company admin',
  Technician: 'Technician',
  Resident: 'Resident',
};

/** "InProgress" -> "In progress". */
export function humanize(value: string): string {
  const words = value.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
}

/** Clarity label class for a status or priority, e.g. "label label-warning". */
@Pipe({ name: 'labelClass' })
export class LabelClassPipe implements PipeTransform {
  transform(value: MaintenanceStatus | MaintenancePriority): string {
    const variant =
      (statusClass as Record<string, string>)[value] ??
      (priorityClass as Record<string, string>)[value] ??
      '';
    return `label ${variant}`.trim();
  }
}

@Pipe({ name: 'humanize' })
export class HumanizePipe implements PipeTransform {
  transform(value: string): string {
    return humanize(value);
  }
}

export function roleName(role: UserRole): string {
  return roleNames[role];
}

@Pipe({ name: 'roleName' })
export class RoleNamePipe implements PipeTransform {
  transform(role: UserRole): string {
    return roleName(role);
  }
}
