mergeInto(LibraryManager.library, {
    // Function to enable gyroscope and send data back to Unity
    EnableGyroscope: function() {
        if (window.DeviceOrientationEvent) {
            window.addEventListener("deviceorientation", function(event) {
                var x = event.beta;  // Front-to-back tilt
                var y = event.gamma; // Left-to-right tilt
                var z = event.alpha; // Compass direction

                // Send data back to Unity using SendMessage
                var data = x + ',' + y + ',' + z;
                unityInstance.SendMessage('Main Camera', 'UpdateGyroscope', data);
            }, true);
        } else {
            console.log("Gyroscope is not supported on this device");
        }
    },

    // Function to redirect to a specified URL in WebGL
    RedirectWebGL: function(url) {
        window.location.href = Pointer_stringify(url);  // Redirect to the specified URL
    },

    // Function to close the browser tab or window in WebGL
    CloseWebGL: function() {
        window.close();  // Close the browser window or tab
    }
});
