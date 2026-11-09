import {
  ClarityIcons,
  angleIcon,
  buildingIcon,
  exclamationCircleIcon,
  logoutIcon,
  organizationIcon,
  searchIcon,
  tasksIcon,
  userIcon,
  wrenchIcon,
} from '@clr/angular';

/** Clarity ships icon shapes separately; only these end up in the bundle. */
export function registerIcons(): void {
  ClarityIcons.addIcons(
    angleIcon,
    buildingIcon,
    exclamationCircleIcon,
    logoutIcon,
    organizationIcon,
    searchIcon,
    tasksIcon,
    userIcon,
    wrenchIcon,
  );
}
