import React from 'react';
import { Tabs } from 'expo-router';
import { Text } from 'react-native';

const icons: Record<string, string> = {
  dashboard: '⌂',
  explore: '⌕',
  applications: '▤',
  notifications: '♧',
  profile: '◎',
};

export default function TabsLayout() {
  return (
    <Tabs
      screenOptions={({ route }) => ({
        headerShown: false,
        tabBarActiveTintColor: '#687DE5',
        tabBarInactiveTintColor: '#969CB0',
        tabBarStyle: {
          height: 76,
          paddingTop: 9,
          paddingBottom: 10,
          backgroundColor: '#FFFFFF',
          borderTopColor: '#ECEEFF',
          borderTopWidth: 1,
          elevation: 12,
          shadowColor: '#202944',
          shadowOpacity: 0.07,
          shadowRadius: 10,
          shadowOffset: { width: 0, height: -3 },
        },
        tabBarLabelStyle: {
          fontSize: 10,
          fontWeight: '700',
          marginTop: 3,
        },
        tabBarIcon: ({ color }) => (
          <Text style={{ color, fontSize: 24, fontWeight: '700' }}>
            {icons[route.name] || '•'}
          </Text>
        ),
      })}
    >
      <Tabs.Screen
        name="dashboard"
        options={{ title: 'Accueil', tabBarLabel: 'Accueil' }}
      />
      <Tabs.Screen
        name="explore"
        options={{ title: 'Projets', tabBarLabel: 'Projets' }}
      />
      <Tabs.Screen
        name="applications"
        options={{ title: 'Candidatures', tabBarLabel: 'Candidatures' }}
      />
      <Tabs.Screen
        name="notifications"
        options={{ title: 'Notifications', tabBarLabel: 'Alertes' }}
      />
      <Tabs.Screen
        name="profile"
        options={{ title: 'Profil', tabBarLabel: 'Profil' }}
      />
    </Tabs>
  );
}
